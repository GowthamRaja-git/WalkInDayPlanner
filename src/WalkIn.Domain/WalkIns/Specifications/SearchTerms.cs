namespace WalkIn.Domain.WalkIns.Specifications;

/// <summary>Turns a search phrase like " .NET  Developer " into its terms: [".net", "developer"].</summary>
public static class SearchTerms
{
    public static IReadOnlyList<string> From(string phrase) =>
        phrase
            .Split(' ', '\t', '\r', '\n')
            .Select(term => term.Trim().ToLowerInvariant())
            .Where(term => term.Length > 0)
            .Distinct()
            .ToArray();
}
