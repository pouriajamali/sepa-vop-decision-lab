using System.Text.Json;
using System.Text.Json.Serialization;

namespace VopLab;

public enum EventKind { Start, Deliver, Tick }
public sealed record Step([property: JsonRequired] int AtMs, [property: JsonRequired] EventKind Kind,
    RequestKey? Key, string? Payee, RequestKey? Override);
public sealed record Scenario(string Id, DateTimeOffset StartUtc, Step[] Events);
public sealed record RunResult(string Scenario, string Policy, Trace[] Timeline, Outcome? LastArrivalWins);

public static class ScenarioRunner
{
    public static JsonSerializerOptions Json { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public static Scenario Read(string path) =>
        JsonSerializer.Deserialize<Scenario>(File.ReadAllText(path), Json)
        ?? throw new InvalidDataException("Expected a scenario object.");

    public static RunResult Run(Scenario scenario, PolicyProfile? profile = null)
    {
        var policy = profile ?? PolicyProfile.Baseline;
        return Run(scenario, policy, _ => policy);
    }

    internal static RunResult Run(Scenario scenario, PolicyProfile initial, Func<int, PolicyProfile> assign)
    {
        if (string.IsNullOrWhiteSpace(scenario.Id) || scenario.StartUtc == default ||
            scenario.StartUtc.Offset != TimeSpan.Zero || scenario.Events is not { Length: > 0 })
            throw new InvalidDataException("A scenario ID, UTC start and events are required.");

        var clock = new ReplayClock(scenario.StartUtc);
        var payer = new PayerSession(clock, initial);
        var outbox = new Dictionary<RequestKey, Response>();
        var timeline = new List<Trace>();
        Outcome? lastArrival = null;
        int previous = 0;

        foreach (var step in scenario.Events)
        {
            if (step is null || step.AtMs < previous)
                throw new InvalidDataException("Event times must be nonnegative and nondecreasing.");
            previous = step.AtMs;
            clock.Now = scenario.StartUtc.AddMilliseconds(step.AtMs);

            switch (step.Kind)
            {
                case EventKind.Start:
                    var key = RequireKey(step.Key);
                    var policy = assign(step.AtMs);
                    if (step.Override is not null || !outbox.TryAdd(key, SyntheticPsp.Reply(key, step.Payee, policy)))
                        throw new InvalidDataException("Start requires a fresh request key and no response override.");
                    lastArrival = null;
                    timeline.Add(payer.Start(key, policy));
                    break;
                case EventKind.Deliver:
                    var sentKey = RequireKey(step.Key);
                    if (step.Payee is not null)
                        throw new InvalidDataException("Deliver may only refer to an existing response.");
                    if (!outbox.TryGetValue(sentKey, out var response))
                    {
                        if (outbox.Count != 0)
                            throw new InvalidDataException("Deliver refers to an unknown request.");
                        // An unsolicited message lets the lab exercise the idle session.
                        response = new Response(sentKey, Outcome.Match);
                    }
                    if (step.Override is not null)
                        response = response with { Key = RequireKey(step.Override) };
                    foreach (var trace in payer.Receive(response, sentKey))
                    {
                        if (trace.Decision == Decision.TimedOut)
                            lastArrival = Outcome.Unavailable;
                        if (trace.Received is not null && trace.Active is not null)
                            lastArrival = response.Outcome;
                        timeline.Add(trace with { LastArrivalWins = lastArrival });
                    }
                    break;
                case EventKind.Tick:
                    if (step.Key is not null || step.Payee is not null || step.Override is not null)
                        throw new InvalidDataException("Tick may only advance the clock.");
                    var tick = payer.Tick();
                    if (tick.Decision == Decision.TimedOut)
                        lastArrival = Outcome.Unavailable;
                    timeline.Add(tick with { LastArrivalWins = lastArrival });
                    break;
            }
        }

        return new RunResult(scenario.Id, initial.LabId, timeline.ToArray(), lastArrival);
    }

    private static RequestKey RequireKey(RequestKey? key)
    {
        if (key is null || string.IsNullOrWhiteSpace(key.IntentId) ||
            string.IsNullOrWhiteSpace(key.CorrelationId) || key.PayeeRevision < 1)
            throw new InvalidDataException("Request keys need an intent, positive revision and correlation.");
        return key;
    }

    private sealed class ReplayClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { private get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

internal static class SyntheticPsp
{
    public static Response Reply(RequestKey key, string? payee, PolicyProfile policy) => payee switch
    {
        "original" => new(key, Outcome.Match),
        "edited" => new(key, Outcome.CloseMatch, "Juniper Compass Studio"),
        "unrelated" => new(key, Outcome.NoMatch),
        "offline" => new(key, Outcome.Unavailable, Failure: "ServiceUnavailable"),
        "unknown-account" => new(key, Outcome.Unavailable, Failure: "AccountNotMaintained"),
        "closed-account" => ReplyWithDetail(key, policy, UnavailableDetail.ClosedAccount),
        "out-of-scope-account" => ReplyWithDetail(key, policy, UnavailableDetail.AccountOutOfScope),
        _ => throw new InvalidDataException("Unknown synthetic payee.")
    };

    private static Response ReplyWithDetail(RequestKey key, PolicyProfile policy, UnavailableDetail detail) =>
        new(key, Outcome.Unavailable, Failure: "VerificationNotPossible",
            Detail: policy.IncludesUnavailableDetail ? detail : null);
}
