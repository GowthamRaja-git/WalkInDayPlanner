using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.ValueObjects;

/// <summary>Daily walk-in hours, e.g. 10:00–13:00. Same-day windows only.</summary>
public sealed record TimeWindow
{
    public TimeWindow(TimeOnly start, TimeOnly end)
    {
        if (end <= start)
        {
            throw new DomainException($"Time window end {end:HH:mm} must be after its start {start:HH:mm}.");
        }

        Start = start;
        End = end;
    }

    public TimeOnly Start { get; }

    public TimeOnly End { get; }

    public bool Overlaps(TimeWindow other) => Start < other.End && other.Start < End;
}
