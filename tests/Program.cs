using System.Text.Json;
using VopLab;

var checks = 0;
var fixtures = args.Single();
foreach (var oraclePath in Directory.EnumerateFiles(fixtures, "*.expected.json").Order())
{
    if (Path.GetFileName(oraclePath) == "policy.expected.json")
        continue;
    var fixturePath = oraclePath.Replace(".expected.json", ".json", StringComparison.Ordinal);
    var actual = ScenarioRunner.Run(ScenarioRunner.Read(fixturePath));
    var expected = JsonSerializer.Deserialize<Oracle>(File.ReadAllText(oraclePath), ScenarioRunner.Json)!;
    Check(actual.Timeline.Select(trace => trace.Visible).SequenceEqual(expected.Visible), actual.Scenario + " outcomes");
    Check(actual.Timeline.Select(trace => trace.Decision).SequenceEqual(expected.Decisions), actual.Scenario + " decisions");
    Check(actual.LastArrivalWins == expected.LastArrivalWins, actual.Scenario + " last-arrival comparator");
}
var reference = ScenarioRunner.Run(ScenarioRunner.Read(Path.Combine(fixtures, "late-revision.json")));
var after = reference.Timeline[^1];
Check(after.AtUtc == DateTimeOffset.Parse("2026-12-10T09:00:01.200Z"), "virtual UTC");
Check(after.RegisteredName == "Juniper Compass Studio" && after.Received?.RegisteredName is null, "Close Match name survives");
Check(after.Policy == "sample-v1.1" && after.Active?.PayeeRevision == 2 &&
    after.Received?.Key.PayeeRevision == 1, "audit retains both bindings");

var noMatch = ScenarioRunner.Run(ScenarioRunner.Read(Path.Combine(fixtures, "no-match.json"))).Timeline[^1];
var unavailable = ScenarioRunner.Run(ScenarioRunner.Read(Path.Combine(fixtures, "unavailable.json"))).Timeline[^1];
Check(noMatch.Failure is null && unavailable.Failure == "ServiceUnavailable", "negative and unavailable stay distinct");
Check(noMatch.Notice != unavailable.Notice && noMatch.Notice is not null && unavailable.Notice is not null, "distinct notices");

var key = new RequestKey("a", 1, "b");
var session = new PayerSession(TimeProvider.System, PolicyProfile.Baseline);
session.Start(key);
_ = session.Receive(new Response(key, Outcome.Match)).Single();
Check(session.Receive(new Response(key, Outcome.NoMatch)).Single() is
    { Decision: Decision.AlreadyResolved, Visible: Outcome.Match }, "conflicting completion cannot displace an accepted result");

var policyOracle = Load<PolicyOracle>("policy.expected.json");
Check(PolicyProfile.Profiles.Select(profile => new[]
    { profile.LabId, profile.EpcRulebook, profile.PublishedEffectiveDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) })
    .Zip(policyOracle.Profiles, (actual, expected) => actual.SequenceEqual(expected)).All(equal => equal)
    && PolicyProfile.Profiles.Count == policyOracle.Profiles.Length, "timeline metadata");
Check(reference.Policy == policyOracle.DefaultPolicy, "future is opt-in");

foreach (var profile in PolicyProfile.Profiles)
{
    var late = Run("late-revision", profile).Timeline[^1];
    var expired = Run("timeout", profile).Timeline[^1];
    Check(late is { RegisteredName: "Juniper Compass Studio" } &&
        late.Visible == policyOracle.LateRevision && late.Decision == policyOracle.StaleDecision &&
        late.Policy == profile.LabId, profile.LabId + " late replay");
    Check(expired.Visible == policyOracle.Timeout && expired.Failure == "Timeout" &&
        expired.Decision == Decision.AfterDeadline && expired.Notice == ReferenceNotice(),
        profile.LabId + " local timeout remains distinct");
    Check(expired.Detail is null && expired.Received?.Detail is null, profile.LabId + " local timeout carries no PSP detail");
    Check(Run("no-match", profile).Timeline[^1].Notice == noMatch.Notice,
        profile.LabId + " No Match notice");
    Check(Run("unavailable", profile).Timeline[^1].Notice!.StartsWith(policyOracle.ServiceNotice, StringComparison.Ordinal),
        profile.LabId + " known service cause");
    Check(Run("account-unavailable", profile).Timeline[^1].Notice!.StartsWith(policyOracle.AccountNotice, StringComparison.Ordinal),
        profile.LabId + " known account cause");
}
foreach (var profile in new[] { PolicyProfile.Baseline, PolicyProfile.Interim })
{
    Check(Run("closed-account", profile).Timeline[^1] is { Visible: Outcome.Unavailable, Detail: null },
        profile.LabId + " no future detail");
    Check(Run("out-of-scope-account", profile).Timeline[^1].Notice == ReferenceNotice(),
        profile.LabId + " generic wording without detail");
}
var closed = Run("closed-account", PolicyProfile.Future).Timeline[^1];
Check(closed is { Visible: Outcome.Unavailable, Detail: UnavailableDetail.ClosedAccount,
    Received.Detail: UnavailableDetail.ClosedAccount } &&
    closed.Notice!.StartsWith(policyOracle.ClosedNotice, StringComparison.Ordinal), "future closed account");
var outOfScope = Run("out-of-scope-account", PolicyProfile.Future).Timeline[^1];
Check(outOfScope is { Visible: Outcome.Unavailable, Detail: UnavailableDetail.AccountOutOfScope,
    Received.Detail: UnavailableDetail.AccountOutOfScope } &&
    outOfScope.Notice!.StartsWith(policyOracle.OutOfScopeNotice, StringComparison.Ordinal), "future out-of-scope account");

var names = NameStudy.Compare(NameStudy.Read(Path.Combine(fixtures, "names", "pairs.json")));
var nameOracle = Load<NameOracle>("names/pairs.expected.json");
Check(names.Exact == nameOracle.Exact, "exact confusion counts");
Check(names.Folded == nameOracle.Folded, "folded confusion counts");
Check(names.Cases.Where(row => row.ExactAccepted).Select(row => row.Case.Id).SequenceEqual(nameOracle.ExactAccepted),
    "exact accepted pairs");
Check(names.Cases.Where(row => row.FoldedAccepted).Select(row => row.Case.Id).SequenceEqual(nameOracle.FoldedAccepted),
    "folded accepted pairs");

if (checks < 84)
    throw new InvalidOperationException("Fixture assertions did not run.");

RunResult Run(string id, PolicyProfile policy) =>
    ScenarioRunner.Run(ScenarioRunner.Read(Path.Combine(fixtures, id + ".json")), policy);
string? ReferenceNotice() => Run("timeout", PolicyProfile.Baseline).Timeline[^1].Notice;
T Load<T>(string path) =>
    JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(fixtures, path)), ScenarioRunner.Json)!;
Console.WriteLine($"PASS {checks} checks");

void Check(bool success, string name)
{
    if (!success)
        throw new InvalidOperationException(name);
    checks++;
}

internal sealed record Oracle(Outcome[] Visible, Decision[] Decisions, Outcome? LastArrivalWins);

internal sealed record PolicyOracle(string[][] Profiles, string DefaultPolicy, Outcome LateRevision,
    Decision StaleDecision, Outcome Timeout, string ServiceNotice, string AccountNotice, string ClosedNotice, string OutOfScopeNotice);
internal sealed record NameOracle(NameMetrics Exact, NameMetrics Folded, string[] ExactAccepted, string[] FoldedAccepted);
