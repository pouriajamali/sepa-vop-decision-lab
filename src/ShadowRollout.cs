// Copyright (c) 2026 Pouria Jamali. SPDX-License-Identifier: MIT
using System.Security.Cryptography;
using System.Text.Json;

namespace VopLab;

internal sealed record Assignment(string Policy, DateOnly AssignedOn, Scenario Input, string InputSha256, Trace Decision);
internal sealed record PolicyChange(string Digest, Outcome ActiveOutcome, Outcome ShadowOutcome,
    string? ActiveFailure, string? ShadowFailure, UnavailableDetail? ActiveDetail,
    UnavailableDetail? ShadowDetail, string? ActiveNotice, string? ShadowNotice);
internal sealed record ShadowReport(Assignment Active, Assignment Shadow, Trace Visible, PolicyChange? Diff);

internal static class ShadowRollout
{
    public static Assignment Assign(Scenario input, PolicyProfile profile, DateOnly? assignedOn = null)
    {
        // Clone the captured input so an in-process caller cannot edit its original event array.
        var bytes = JsonSerializer.SerializeToUtf8Bytes(input, ScenarioRunner.Json);
        var snapshot = JsonSerializer.Deserialize<Scenario>(bytes, ScenarioRunner.Json)!;
        var decision = ScenarioRunner.Run(snapshot, profile).Timeline[^1];
        return new(profile.LabId, assignedOn ?? DateOnly.FromDateTime(input.StartUtc.UtcDateTime),
            snapshot, Hash(bytes), decision);
    }

    public static bool Replay(Assignment assignment)
    {
        var repeated = Assign(assignment.Input, PolicyProfile.Parse(assignment.Policy), assignment.AssignedOn);
        return repeated.InputSha256 == assignment.InputSha256 && repeated.Decision == assignment.Decision;
    }

    public static ShadowReport Compare(Scenario input)
    {
        var active = Assign(input, PolicyProfile.Baseline);
        var shadow = Assign(input, PolicyProfile.Future);
        var old = active.Decision;
        var candidate = shadow.Decision;
        var before = (old.Visible, old.Failure, old.Detail, old.Notice);
        var after = (candidate.Visible, candidate.Failure, candidate.Detail, candidate.Notice);
        var diff = before == after ? null : new PolicyChange(
            Hash(JsonSerializer.SerializeToUtf8Bytes(new {
                active.InputSha256, policies = new[] { active.Policy, shadow.Policy },
                before = new { old.Visible, old.Failure, old.Detail, old.Notice },
                after = new { candidate.Visible, candidate.Failure, candidate.Detail, candidate.Notice }
            }, ScenarioRunner.Json)),
            old.Visible, candidate.Visible, old.Failure, candidate.Failure,
            old.Detail, candidate.Detail, old.Notice, candidate.Notice);
        return new(active, shadow, old, diff);
    }

    private static string Gate(ShadowReport report, DateOnly assignmentDate, string? reviewedDigest,
        Outcome expectedActive, string? expectedFailure)
    {
        if (!Replay(report.Active) || !Replay(report.Shadow) || report.Visible != report.Active.Decision ||
            report.Active.Decision.Visible != expectedActive || report.Active.Decision.Failure != expectedFailure ||
            report.Active.Decision.Decision != Decision.Applied ||
            report.Shadow.Decision.Visible != report.Active.Decision.Visible ||
            report.Shadow.Decision.Decision != report.Active.Decision.Decision)
            return "HOLD_ACTIVE_REGRESSION";
        if (report.Diff is not null && report.Diff.Digest != reviewedDigest)
            return "HOLD_UNREVIEWED_DIFF";
        if (assignmentDate < PolicyProfile.Future.PublishedEffectiveDate)
            return "HOLD_BEFORE_EFFECTIVE_DATE";
        return "READY_FOR_NEW_ASSIGNMENTS";
    }

    public static object Demo(Scenario input)
    {
        var report = Compare(input);
        var after = PolicyProfile.Future.PublishedEffectiveDate;
        string? review = report.Diff?.Digest;
        string Evaluate(DateOnly date, string? digest, Outcome active = Outcome.Unavailable) =>
            Gate(report, date, digest, active, "VerificationNotPossible");
        var ready = Evaluate(after, review);
        var selected = ready == "READY_FOR_NEW_ASSIGNMENTS" ? PolicyProfile.Future : PolicyProfile.Baseline;
        var prior = Assign(input, selected, after);
        var next = Assign(input with { Id = input.Id + "-after-rollback" }, PolicyProfile.Baseline, after.AddDays(1));
        return new {
            report.Active, report.Shadow, report.Visible, report.Diff,
            simulatedReview = new { role = "payments-policy-reviewer", digest = review, assignmentDate = after },
            unreviewedDisposition = Evaluate(after, null),
            earlyDisposition = Evaluate(after.AddDays(-1), review),
            reviewedDisposition = ready,
            regressionDisposition = Evaluate(after, review, Outcome.NoMatch),
            rollbackNewPolicy = next.Policy,
            beforeRollback = prior,
            afterRollback = next,
            priorReplayEqual = Replay(prior) && Replay(report.Active)
        };
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
