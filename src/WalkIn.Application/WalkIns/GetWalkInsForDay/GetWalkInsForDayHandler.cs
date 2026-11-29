using Microsoft.Extensions.Options;
using WalkIn.Application.Abstractions.Messaging;
using WalkIn.Application.Abstractions.Persistence;
using WalkIn.Application.Options;
using WalkIn.Domain.WalkIns;
using WalkIn.Domain.WalkIns.Specifications;

namespace WalkIn.Application.WalkIns.GetWalkInsForDay;

internal sealed class GetWalkInsForDayHandler(
    IWalkInDriveRepository repository,
    IOptions<SearchDefaultsOptions> searchDefaults,
    TimeProvider timeProvider)
    : IRequestHandler<GetWalkInsForDayQuery, WalkInsForDayResult>
{
    public async Task<WalkInsForDayResult> Handle(GetWalkInsForDayQuery request, CancellationToken cancellationToken)
    {
        var options = searchDefaults.Value;
        var day = request.Date ?? Today(options.TimeZoneId);

        var keywords = Clean(request.Keywords);
        if (keywords.Count == 0)
        {
            keywords = Clean(options.Keywords);
        }

        // The use case is "open that day AND matches a search": two named rules combined.
        var specification = new OpenOnDateSpecification(day)
            .And(new MatchesKeywordsSpecification(keywords));

        var drives = await repository.ListAsync(specification, cancellationToken);

        // A day list is small (tens of rows), so sorting in memory is fine and keeps the repository generic.
        var items = drives
            .OrderBy(d => d.Hours.Start)
            .ThenBy(d => d.Company.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToSummary)
            .ToList();

        return new WalkInsForDayResult(day, keywords, items);
    }

    /// <summary>
    /// TimeProvider is injected instead of calling DateTime.Now, so tests can
    /// fix the clock (FakeTimeProvider) and the result doesn't depend on when they run.
    /// </summary>
    private DateOnly Today(string timeZoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var localNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone);
        return DateOnly.FromDateTime(localNow.DateTime);
    }

    private static List<string> Clean(IEnumerable<string>? keywords) =>
        (keywords ?? [])
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Select(k => k.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static WalkInSummary ToSummary(WalkInDrive drive) => new(
        drive.Id.Value,
        drive.Title,
        drive.Company.Name,
        drive.Role,
        drive.Skills.Select(s => s.Name).ToList(),
        drive.Experience.MinYears,
        drive.Experience.MaxYears,
        drive.Dates.From,
        drive.Dates.To,
        drive.Hours.Start,
        drive.Hours.End,
        drive.Venue.Address,
        drive.Venue.City,
        drive.TrustScore,
        drive.Source.Url);
}
