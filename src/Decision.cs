using System.Text.Json.Serialization;

namespace VopLab;

public enum Outcome { Pending, Match, CloseMatch, NoMatch, Unavailable }
public enum UnavailableDetail { ClosedAccount, AccountOutOfScope }

public enum Decision
{
    Requested, Waiting, Applied, TimedOut, AfterDeadline, NoActiveRequest,
    DifferentIntent, SupersededRevision, DifferentCorrelation,
    DuplicateResponse, AlreadyResolved, MisattributedResponse
}

public sealed record RequestKey(string IntentId, int PayeeRevision, string CorrelationId);
public sealed record Response(RequestKey Key, Outcome Outcome, string? RegisteredName = null,
    string? Failure = null, UnavailableDetail? Detail = null);
public sealed record Trace(DateTimeOffset AtUtc, Decision Decision, string Policy,
    RequestKey? Active, Outcome Visible, string? RegisteredName, string? Failure,
    UnavailableDetail? Detail, string? Notice, Response? Received, Outcome? LastArrivalWins = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RequestKey? ReplyOrigin { get; init; }
}

public sealed class PayerSession(TimeProvider clock, PolicyProfile policy)
{
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(5);
    private RequestKey? active;
    private DateTimeOffset deadline;
    private Outcome visible = Outcome.Pending;
    private Response? accepted;
    private bool timedOut;
    private readonly PolicyProfile defaultPolicy = policy;
    private PolicyProfile assignedPolicy = policy;

    public Trace Start(RequestKey key) => Start(key, defaultPolicy);

    internal Trace Start(RequestKey key, PolicyProfile requestPolicy)
    {
        var now = clock.GetUtcNow();
        active = key;
        assignedPolicy = requestPolicy;
        deadline = now + Window;
        visible = Outcome.Pending;
        accepted = null;
        timedOut = false;
        return Snapshot(now, Decision.Requested);
    }

    public Trace Tick()
    {
        var now = clock.GetUtcNow();
        return Expire(now) ?? Snapshot(now, Decision.Waiting);
    }

    public Trace[] Receive(Response response) => Receive(response, response.Key);

    internal Trace[] Receive(Response response, RequestKey replyOrigin)
    {
        var now = clock.GetUtcNow();
        var expiry = Expire(now);
        var decision = active switch
        {
            null => Decision.NoActiveRequest,
            _ when response.Key.IntentId != active.IntentId => Decision.DifferentIntent,
            _ when response.Key.PayeeRevision != active.PayeeRevision => Decision.SupersededRevision,
            _ when response.Key.CorrelationId != active.CorrelationId => Decision.DifferentCorrelation,
            _ when replyOrigin != response.Key => Decision.MisattributedResponse,
            _ when timedOut => Decision.AfterDeadline,
            _ when response == accepted => Decision.DuplicateResponse,
            _ when accepted is not null => Decision.AlreadyResolved,
            _ => Decision.Applied
        };

        if (decision == Decision.Applied)
        {
            accepted = response;
            visible = response.Outcome;
        }
        var receipt = Snapshot(now, decision, response);
        if (decision == Decision.MisattributedResponse)
            receipt = receipt with { ReplyOrigin = replyOrigin };
        return expiry is null ? [receipt] : [expiry, receipt];
    }

    private Trace? Expire(DateTimeOffset now)
    {
        if (active is null || visible != Outcome.Pending || now < deadline)
            return null;

        visible = Outcome.Unavailable;
        timedOut = true;
        return Snapshot(now, Decision.TimedOut);
    }

    private Trace Snapshot(DateTimeOffset now, Decision decision, Response? received = null)
    {
        var failure = timedOut ? "Timeout" : accepted?.Failure;
        return new Trace(now, decision, assignedPolicy.LabId, active, visible, accepted?.RegisteredName,
            failure, accepted?.Detail, assignedPolicy.PayerNotice(visible, failure, accepted?.Detail), received);
    }
}
