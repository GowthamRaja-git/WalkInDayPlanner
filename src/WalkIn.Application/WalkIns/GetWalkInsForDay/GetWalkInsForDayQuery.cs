using WalkIn.Application.Abstractions.Messaging;

namespace WalkIn.Application.WalkIns.GetWalkInsForDay;

/// <summary>
/// "Which walk-ins are open on this day for my searches?"
/// Null <paramref name="Date"/> means today (in the configured time zone);
/// null or empty <paramref name="Keywords"/> means the default searches.
/// </summary>
public sealed record GetWalkInsForDayQuery(DateOnly? Date = null, IReadOnlyList<string>? Keywords = null)
    : IQuery<WalkInsForDayResult>;

/// <summary>The resolved date and keywords are echoed back so the UI can show what was searched.</summary>
public sealed record WalkInsForDayResult(DateOnly Date, IReadOnlyList<string> Keywords, IReadOnlyList<WalkInSummary> Items);

/// <summary>A flat DTO for the day list. Domain objects never leave the Application layer.</summary>
public sealed record WalkInSummary(
    Guid Id,
    string Title,
    string Company,
    string Role,
    IReadOnlyList<string> Skills,
    int ExperienceMinYears,
    int? ExperienceMaxYears,
    DateOnly FromDate,
    DateOnly ToDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string Address,
    string City,
    int TrustScore,
    string? SourceUrl);
