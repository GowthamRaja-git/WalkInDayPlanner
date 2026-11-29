using System.Linq.Expressions;
using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.Specifications;

/// <summary>
/// Matches drives for any of the user's search phrases. Within one phrase every
/// word must appear (in any order) in the title, role, company or skills:
/// ".NET Developer" matches "Senior Developer – .NET Core". Phrases are OR'd:
/// [".NET Developer", "Azure .NET Developer"] matches drives that fit either.
///
/// The rule is built by combining small specifications, which shows why the
/// pattern's And/Or composition is useful.
/// </summary>
public sealed class MatchesKeywordsSpecification : Specification<WalkInDrive>
{
    private readonly Specification<WalkInDrive> _combined;

    public MatchesKeywordsSpecification(IEnumerable<string> phrases)
    {
        var phraseSpecs = phrases
            .Select(SearchTerms.From)
            .Where(terms => terms.Count > 0)
            .Select(terms => terms
                .Select(term => (Specification<WalkInDrive>)new SearchTextContainsSpecification(term))
                .Aggregate((all, next) => all.And(next)))
            .ToList();

        // No phrases means no keyword filter at all.
        _combined = phraseSpecs.Count == 0
            ? All
            : phraseSpecs.Aggregate((any, next) => any.Or(next));
    }

    public override Expression<Func<WalkInDrive, bool>> ToExpression() => _combined.ToExpression();
}

/// <summary>One lower-case term somewhere in <see cref="WalkInDrive.SearchText"/>.</summary>
public sealed class SearchTextContainsSpecification(string term) : Specification<WalkInDrive>
{
    public string Term { get; } = term.ToLowerInvariant();

    public override Expression<Func<WalkInDrive, bool>> ToExpression()
    {
        var term = Term;
        return drive => drive.SearchText.Contains(term);
    }
}
