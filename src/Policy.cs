namespace VopLab;

public sealed record PolicyProfile(
    string LabId, string EpcRulebook, DateOnly PublishedEffectiveDate, string Label, string ReplayBehavior, bool IncludesUnavailableDetail = false)
{
    public static PolicyProfile Baseline { get; } = new("sample-v1.1", "1.1", new(2026, 9, 20),
        "December 2026 baseline", "Bound response and known failure notices");

    public static PolicyProfile Interim { get; } = new("sample-v1.2", "1.2", new(2027, 5, 16),
        "Future · interim", "Same replay behavior as v1.1");

    public static PolicyProfile Future { get; } = new("preview-v2.0", "2.0", new(2027, 11, 28),
        "Future preview · rulebook only", "Expose selected AT-R012 categories in the offline replay",
        IncludesUnavailableDetail: true);

    public static IReadOnlyList<PolicyProfile> Profiles { get; } =
        Array.AsReadOnly(new[] { Baseline, Interim, Future });

    public static PolicyProfile Parse(string id) =>
        Profiles.SingleOrDefault(profile => profile.LabId == id)
        ?? throw new InvalidDataException("Unknown policy. Use matrix to list available profiles.");

    public string? PayerNotice(Outcome outcome, string? failure, UnavailableDetail? detail) => outcome switch
    {
        Outcome.NoMatch => "The entered name does not match. Continuing could send funds to a different payee.",
        Outcome.Unavailable => UnavailableNotice(failure, detail),
        _ => null
    };

    private static string UnavailableNotice(string? failure, UnavailableDetail? detail)
    {
        const string risk = " Continuing could send funds to a different payee.";
        var explanation = (failure, detail) switch
        {
            (_, UnavailableDetail.ClosedAccount) => "The responding PSP reports that the test account is closed.",
            (_, UnavailableDetail.AccountOutOfScope) => "The responding PSP reports that the test account is outside VoP scope.",
            ("ServiceUnavailable", _) => "The responding PSP's verification service is unavailable.",
            ("AccountNotMaintained", _) => "The responding PSP does not maintain the supplied test account.",
            _ => "Verification could not be completed."
        };
        return explanation + risk;
    }
}
