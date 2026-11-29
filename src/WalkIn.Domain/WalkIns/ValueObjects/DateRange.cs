using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.ValueObjects;

/// <summary>
/// Value object pattern: a small immutable type defined only by its values.
/// A <c>record</c> gives value equality for free (two ranges 3–5 Dec are equal),
/// and the constructor guarantees an invalid range (To before From) can never exist.
/// Every place that uses a DateRange can trust it without re-checking.
/// </summary>
public sealed record DateRange
{
    public DateRange(DateOnly from, DateOnly to)
    {
        if (to < from)
        {
            throw new DomainException($"Date range end {to:yyyy-MM-dd} is before its start {from:yyyy-MM-dd}.");
        }

        From = from;
        To = to;
    }

    public DateOnly From { get; }

    public DateOnly To { get; }

    public static DateRange SingleDay(DateOnly day) => new(day, day);

    /// <summary>True when <paramref name="day"/> is inside the range, both ends included.</summary>
    public bool Contains(DateOnly day) => From <= day && day <= To;

    public int Days => To.DayNumber - From.DayNumber + 1;
}
