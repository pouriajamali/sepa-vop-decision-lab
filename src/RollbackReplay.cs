// Copyright (c) 2026 Pouria Jamali. SPDX-License-Identifier: MIT
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VopLab;

internal sealed record PolicySwitch([property: JsonRequired] int AtMs, string Policy);
internal sealed record RollbackFixture(Scenario Scenario, PolicySwitch[] PrimarySchedule, string ShadowPolicy);
internal sealed record RollbackReport(string Scenario, DateTimeOffset StartUtc, PolicySwitch[] PrimarySchedule, string ShadowPolicy,
    Trace[] Primary, Trace[]? Shadow);

internal static class RollbackReplay
{
    public static RollbackFixture Read(string path) =>
        JsonSerializer.Deserialize<RollbackFixture>(File.ReadAllText(path), ScenarioRunner.Json)
        ?? throw new InvalidDataException("Expected a rollback fixture object.");

    public static RollbackReport Run(RollbackFixture fixture, bool includeShadow = true)
    {
        if (fixture.Scenario is null || fixture.PrimarySchedule is not { Length: > 0 } schedule ||
            schedule[0]?.AtMs != 0)
            throw new InvalidDataException("A scenario and a primary policy schedule beginning at zero are required.");

        var policies = new PolicyProfile[schedule.Length];
        var previous = -1;
        for (var index = 0; index < schedule.Length; index++)
        {
            var change = schedule[index];
            if (change is null || change.AtMs <= previous)
                throw new InvalidDataException("Primary policy switch times must increase strictly.");
            policies[index] = PolicyProfile.Parse(change.Policy);
            previous = change.AtMs;
        }

        // Start events arrive in chronological order. Existing requests retain their assigned policy.
        var current = 0;
        PolicyProfile Assign(int atMs)
        {
            while (current + 1 < schedule.Length && schedule[current + 1].AtMs <= atMs)
                current++;
            return policies[current];
        }

        var shadowPolicy = PolicyProfile.Parse(fixture.ShadowPolicy);
        var primary = ScenarioRunner.Run(fixture.Scenario, policies[0], Assign);
        var shadow = includeShadow ? ScenarioRunner.Run(fixture.Scenario, shadowPolicy).Timeline : null;
        return new(fixture.Scenario.Id, fixture.Scenario.StartUtc, schedule, shadowPolicy.LabId, primary.Timeline, shadow);
    }
}
