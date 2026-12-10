using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VopLab;

public sealed record NameCase(string Id, string Category, string Entered, string Registered,
    [property: JsonRequired] bool SameEntity, string TruthBasis);
public sealed record NameComparison(NameCase Case, bool ExactAccepted, bool FoldedAccepted);
public sealed record NameMetrics(int TrueMatch, int TrueNonMatch, int FalseMatch, int FalseNonMatch);
public sealed record NameReport(NameComparison[] Cases, NameMetrics Exact, NameMetrics Folded);

public static class NameStudy
{
    public static NameCase[] Read(string path) =>
        JsonSerializer.Deserialize<NameCase[]>(File.ReadAllText(path), ScenarioRunner.Json)
        ?? throw new InvalidDataException("Expected an array of labelled name pairs.");

    public static NameReport Compare(NameCase[] cases)
    {
        if (cases.Length == 0 || cases.Any(item => item is null ||
            new[] { item.Id, item.Category, item.Entered, item.Registered, item.TruthBasis }
                .Any(string.IsNullOrWhiteSpace)) ||
            cases.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != cases.Length)
            throw new InvalidDataException("Name pairs require complete labels and unique IDs.");

        var rows = cases.Select(item => new NameComparison(item,
            string.Equals(item.Entered, item.Registered, StringComparison.Ordinal),
            FoldedMatch(item.Entered, item.Registered))).ToArray();
        return new NameReport(rows, Score(rows, row => row.ExactAccepted),
            Score(rows, row => row.FoldedAccepted));
    }

    // This permissive experimental comparison is independent of PSP response generation.
    private static bool FoldedMatch(string left, string right)
    {
        var entered = Tokens(left);
        var registered = Tokens(right);
        if (entered.Length == 0 || entered.Length != registered.Length)
            return false;

        bool exactToken = false;
        for (int index = 0; index < entered.Length; index++)
        {
            if (entered[index] == registered[index])
            {
                exactToken = true;
                continue;
            }

            if (!InitialOf(entered[index], registered[index]) && !InitialOf(registered[index], entered[index]))
                return false;
        }

        return exactToken;
    }

    private static bool InitialOf(string initial, string word) =>
        Rune.TryGetRuneAt(initial, 0, out var rune) && initial.Length == rune.Utf16SequenceLength &&
        word.StartsWith(initial, StringComparison.Ordinal);

    private static string[] Tokens(string value)
    {
        var text = new StringBuilder();
        foreach (var rune in value.Normalize(NormalizationForm.FormD).EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or
                UnicodeCategory.EnclosingMark)
                continue;
            text.Append(Rune.IsLetterOrDigit(rune) ? Rune.ToUpperInvariant(rune).ToString() : " ");
        }
        return text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private static NameMetrics Score(NameComparison[] rows, Func<NameComparison, bool> accepts) => new(
        rows.Count(row => row.Case.SameEntity && accepts(row)),
        rows.Count(row => !row.Case.SameEntity && !accepts(row)),
        rows.Count(row => !row.Case.SameEntity && accepts(row)),
        rows.Count(row => row.Case.SameEntity && !accepts(row)));
}
