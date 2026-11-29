using System.Linq.Expressions;
using WalkIn.Domain.Common;
using WalkIn.Domain.WalkIns;
using WalkIn.Domain.WalkIns.Specifications;
using WalkIn.Tests.Builders;

namespace WalkIn.Domain.Tests.Specifications;

public class SpecificationCompositionTests
{
    private sealed class GreaterThan(int limit) : Specification<int>
    {
        public override Expression<Func<int, bool>> ToExpression() => x => x > limit;
    }

    private sealed class LessThan(int limit) : Specification<int>
    {
        public override Expression<Func<int, bool>> ToExpression() => x => x < limit;
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(1, false)]
    [InlineData(10, false)]
    public void And_requires_both(int value, bool expected) =>
        new GreaterThan(2).And(new LessThan(8)).IsSatisfiedBy(value).ShouldBe(expected);

    [Theory]
    [InlineData(1, true)]
    [InlineData(5, false)]
    [InlineData(10, true)]
    public void Or_requires_either(int value, bool expected) =>
        new LessThan(2).Or(new GreaterThan(8)).IsSatisfiedBy(value).ShouldBe(expected);

    [Fact]
    public void Not_inverts() => new GreaterThan(2).Not().IsSatisfiedBy(1).ShouldBeTrue();

    [Fact]
    public void Combined_expression_has_a_single_parameter_so_LINQ_providers_can_translate_it()
    {
        var expression = new GreaterThan(2).And(new LessThan(8)).ToExpression();

        expression.Parameters.ShouldHaveSingleItem();
        new[] { 1, 5, 9 }.AsQueryable().Where(expression).ShouldBe([5]);
    }
}

public class MatchesKeywordsSpecificationTests
{
    private static WalkInDrive Drive(string title, string role = "Developer", params string[] skills) =>
        new WalkInDriveBuilder().WithTitle(title).WithRole(role).WithSkills(skills.Length == 0 ? ["Git"] : skills).Build();

    [Fact]
    public void All_words_of_a_phrase_must_appear_in_any_order()
    {
        var spec = new MatchesKeywordsSpecification([".NET Developer"]);

        spec.IsSatisfiedBy(Drive("Senior Developer – .NET Core")).ShouldBeTrue();
        spec.IsSatisfiedBy(Drive("Java Backend", "Java Developer")).ShouldBeFalse();
    }

    [Fact]
    public void Matching_ignores_case() =>
        new MatchesKeywordsSpecification(["azure .net developer"])
            .IsSatisfiedBy(Drive("Azure .NET DEVELOPER")).ShouldBeTrue();

    [Fact]
    public void Skills_are_searched_too() =>
        new MatchesKeywordsSpecification(["Blazor"])
            .IsSatisfiedBy(Drive(".NET Walk-in", ".NET Developer", "C#", "Blazor")).ShouldBeTrue();

    [Fact]
    public void Any_phrase_can_match()
    {
        var spec = new MatchesKeywordsSpecification(["Blazor", "Java"]);

        spec.IsSatisfiedBy(Drive("Java Backend", "Java Developer")).ShouldBeTrue();
        spec.IsSatisfiedBy(Drive("Python Data Engineer", "Engineer")).ShouldBeFalse();
    }

    [Fact]
    public void No_phrases_means_no_filter() =>
        new MatchesKeywordsSpecification(["", "  "]).IsSatisfiedBy(Drive("Anything")).ShouldBeTrue();

    [Fact]
    public void Search_terms_are_split_lower_cased_and_de_duplicated() =>
        SearchTerms.From("  .NET  Developer .net ").ShouldBe([".net", "developer"]);
}
