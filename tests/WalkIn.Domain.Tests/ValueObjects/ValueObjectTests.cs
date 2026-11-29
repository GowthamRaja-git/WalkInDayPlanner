using WalkIn.Domain.Common;
using WalkIn.Domain.WalkIns.ValueObjects;

namespace WalkIn.Domain.Tests.ValueObjects;

public class DateRangeTests
{
    private static DateOnly Dec(int day) => new(2026, 12, day);

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void Contains_includes_both_ends(int day, bool expected) =>
        new DateRange(Dec(3), Dec(5)).Contains(Dec(day)).ShouldBe(expected);

    [Fact]
    public void Rejects_end_before_start() =>
        Should.Throw<DomainException>(() => new DateRange(Dec(5), Dec(3)));

    [Fact]
    public void Counts_days_inclusively() => new DateRange(Dec(3), Dec(5)).Days.ShouldBe(3);

    [Fact]
    public void Equal_when_values_are_equal() =>
        new DateRange(Dec(3), Dec(5)).ShouldBe(new DateRange(Dec(3), Dec(5)));
}

public class TimeWindowTests
{
    private static TimeWindow Window(int start, int end) => new(new TimeOnly(start, 0), new TimeOnly(end, 0));

    [Theory]
    [InlineData(13, 10)]
    [InlineData(10, 10)]
    public void Rejects_end_not_after_start(int start, int end) =>
        Should.Throw<DomainException>(() => Window(start, end));

    [Theory]
    [InlineData(11, 15, true)]
    [InlineData(13, 15, false)] // touching ends: you can leave at 13:00 and the next starts at 13:00
    [InlineData(8, 10, false)]
    public void Overlaps_detects_clashes(int start, int end, bool expected) =>
        Window(10, 13).Overlaps(Window(start, end)).ShouldBe(expected);
}

public class ExperienceRangeTests
{
    [Fact]
    public void Rejects_negative_minimum() => Should.Throw<DomainException>(() => new ExperienceRange(-1));

    [Fact]
    public void Rejects_maximum_below_minimum() => Should.Throw<DomainException>(() => new ExperienceRange(5, 3));

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    public void Includes_years_in_range(int years, bool expected) =>
        new ExperienceRange(3, 6).Includes(years).ShouldBe(expected);

    [Fact]
    public void Open_ended_range_includes_any_higher_value() => new ExperienceRange(5).Includes(20).ShouldBeTrue();

    [Fact]
    public void Formats_like_a_job_post()
    {
        new ExperienceRange(3, 6).ToString().ShouldBe("3–6 yrs");
        new ExperienceRange(5).ToString().ShouldBe("5+ yrs");
    }
}

public class SkillTests
{
    [Fact]
    public void Equality_ignores_case() => new Skill("c#").ShouldBe(new Skill("C#"));

    [Fact]
    public void Trims_the_name() => new Skill("  Azure  ").Name.ShouldBe("Azure");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_blank_names(string name) => Should.Throw<DomainException>(() => new Skill(name));

    [Fact]
    public void Rejects_overly_long_names() =>
        Should.Throw<DomainException>(() => new Skill(new string('x', Skill.MaxLength + 1)));
}

public class GeoPointTests
{
    [Theory]
    [InlineData(91, 0)]
    [InlineData(0, 181)]
    public void Rejects_out_of_range_coordinates(double latitude, double longitude) =>
        Should.Throw<DomainException>(() => new GeoPoint(latitude, longitude));

    [Fact]
    public void Accepts_a_real_location() => new GeoPoint(13.0067, 80.2206).Latitude.ShouldBe(13.0067);
}
