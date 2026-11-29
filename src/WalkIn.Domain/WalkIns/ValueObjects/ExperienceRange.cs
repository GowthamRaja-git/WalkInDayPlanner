using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.ValueObjects;

/// <summary>Required experience in whole years, e.g. "3–6 yrs". Max is null for "5+ yrs".</summary>
public sealed record ExperienceRange
{
    public ExperienceRange(int minYears, int? maxYears = null)
    {
        if (minYears < 0)
        {
            throw new DomainException("Minimum experience can't be negative.");
        }

        if (maxYears < minYears)
        {
            throw new DomainException($"Maximum experience {maxYears} is below the minimum {minYears}.");
        }

        MinYears = minYears;
        MaxYears = maxYears;
    }

    public int MinYears { get; }

    public int? MaxYears { get; }

    public static ExperienceRange Any { get; } = new(0);

    public bool Includes(int years) => years >= MinYears && (MaxYears is null || years <= MaxYears);

    public override string ToString() => MaxYears is null ? $"{MinYears}+ yrs" : $"{MinYears}–{MaxYears} yrs";
}
