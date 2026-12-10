using System.Text.Json;
using VopLab;

var checks = 0;
var fixtures = args.Single();
foreach (var oraclePath in Directory.EnumerateFiles(fixtures, "*.expected.json").Order())
{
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
var session = new PayerSession(TimeProvider.System);
session.Start(key);
_ = session.Receive(new Response(key, Outcome.Match)).Single();
Check(session.Receive(new Response(key, Outcome.NoMatch)).Single() is
    { Decision: Decision.AlreadyResolved, Visible: Outcome.Match }, "conflicting completion cannot displace an accepted result");

if (checks < 48)
    throw new InvalidOperationException("Fixture assertions did not run.");
Console.WriteLine($"PASS {checks} checks");

void Check(bool success, string name)
{
    if (!success)
        throw new InvalidOperationException(name);
    checks++;
}

internal sealed record Oracle(Outcome[] Visible, Decision[] Decisions, Outcome? LastArrivalWins);
