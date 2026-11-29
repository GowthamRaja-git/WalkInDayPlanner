using WalkIn.Domain.Common;
using WalkIn.Domain.WalkIns.Events;
using WalkIn.Domain.WalkIns.Specifications;
using WalkIn.Domain.WalkIns.ValueObjects;

namespace WalkIn.Domain.WalkIns;

/// <summary>
/// Aggregate root (DDD): one walk-in interview drive, with its value objects.
/// All changes go through methods on this class (Publish, Expire, Flag), never by
/// setting properties from outside, so the rules about status changes live in one
/// place. Setters are private; EF Core can still set them when loading.
/// </summary>
public sealed class WalkInDrive : Entity<WalkInDriveId>
{
    public const int TitleMaxLength = 200;
    public const int RoleMaxLength = 150;
    public const int TrustScoreMax = 100;

    private readonly List<Skill> _skills = [];
    private readonly List<string> _documentsToBring = [];

    // Used by EF Core when loading from the database.
    private WalkInDrive()
    {
    }

    private WalkInDrive(
        WalkInDriveId id,
        string title,
        Company company,
        string role,
        IEnumerable<Skill> skills,
        ExperienceRange experience,
        DateRange dates,
        TimeWindow hours,
        Venue venue,
        Contact contact,
        IEnumerable<string> documentsToBring,
        string? salary,
        DriveSource source,
        int trustScore)
    {
        Id = id;
        Title = Required(title, nameof(title), TitleMaxLength);
        Company = company;
        Role = Required(role, nameof(role), RoleMaxLength);
        _skills.AddRange(skills.Distinct());
        Experience = experience;
        Dates = dates;
        Hours = hours;
        Venue = venue;
        Contact = contact;
        _documentsToBring.AddRange(documentsToBring.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim()));
        Salary = string.IsNullOrWhiteSpace(salary) ? null : salary.Trim();
        Source = source;
        TrustScore = trustScore is >= 0 and <= TrustScoreMax
            ? trustScore
            : throw new DomainException($"Trust score must be 0..{TrustScoreMax}.");
        Status = WalkInStatus.Draft;
        SearchText = BuildSearchText();
    }

    public string Title { get; private set; } = null!;

    public Company Company { get; private set; } = null!;

    public string Role { get; private set; } = null!;

    public IReadOnlyList<Skill> Skills => _skills;

    public ExperienceRange Experience { get; private set; } = null!;

    /// <summary>The days the drive runs; a 3–5 Dec drive is open on each of those days.</summary>
    public DateRange Dates { get; private set; } = null!;

    /// <summary>The daily walk-in hours.</summary>
    public TimeWindow Hours { get; private set; } = null!;

    public Venue Venue { get; private set; } = null!;

    public Contact Contact { get; private set; } = null!;

    public IReadOnlyList<string> DocumentsToBring => _documentsToBring;

    public string? Salary { get; private set; }

    public DriveSource Source { get; private set; } = null!;

    /// <summary>0–100; higher means more likely genuine. The scoring rules come in a later phase.</summary>
    public int TrustScore { get; private set; }

    public WalkInStatus Status { get; private set; }

    public string? FlagReason { get; private set; }

    /// <summary>
    /// Lower-case text of title, role, company and skills, kept in one column so a
    /// keyword search is a simple "contains" that every database translates the same
    /// way. It is updated whenever those fields change. Azure AI Search replaces
    /// this in Phase 8.
    /// </summary>
    public string SearchText { get; private set; } = null!;

    /// <summary>Factory method: the only way to create a drive, so every new drive starts valid and in Draft.</summary>
    public static WalkInDrive CreateDraft(
        string title,
        Company company,
        string role,
        IEnumerable<Skill> skills,
        ExperienceRange experience,
        DateRange dates,
        TimeWindow hours,
        Venue venue,
        DriveSource source,
        Contact? contact = null,
        IEnumerable<string>? documentsToBring = null,
        string? salary = null,
        int trustScore = 0) =>
        new(
            WalkInDriveId.New(),
            title,
            company,
            role,
            skills,
            experience,
            dates,
            hours,
            venue,
            contact ?? Contact.None,
            documentsToBring ?? [],
            salary,
            source,
            trustScore);

    /// <summary>The key rule from the plan: open on a day = published and the day is in the date range.</summary>
    public bool IsOpenOn(DateOnly day) => new OpenOnDateSpecification(day).IsSatisfiedBy(this);

    public void Publish(DateTimeOffset now)
    {
        if (Status is not (WalkInStatus.Draft or WalkInStatus.Flagged))
        {
            throw new DomainException($"Only a draft or flagged drive can be published; this one is {Status}.");
        }

        Status = WalkInStatus.Published;
        FlagReason = null;
        Raise(new WalkInPublished(Id, now));
    }

    /// <summary>Marks a published drive as expired once its last date has passed.</summary>
    public void Expire(DateOnly today, DateTimeOffset now)
    {
        if (Status != WalkInStatus.Published)
        {
            throw new DomainException($"Only a published drive can expire; this one is {Status}.");
        }

        if (today <= Dates.To)
        {
            throw new DomainException($"The drive is still running until {Dates.To:yyyy-MM-dd}.");
        }

        Status = WalkInStatus.Expired;
        Raise(new WalkInExpired(Id, now));
    }

    public void Flag(string reason, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("A reason is required to flag a drive.");
        }

        if (Status == WalkInStatus.Expired)
        {
            throw new DomainException("An expired drive can't be flagged.");
        }

        Status = WalkInStatus.Flagged;
        FlagReason = reason.Trim();
        Raise(new WalkInFlagged(Id, FlagReason, now));
    }

    private string BuildSearchText() =>
        string.Join(' ', [Title, Role, Company.Name, .. _skills.Select(s => s.Name)]).ToLowerInvariant();

    private static string Required(string value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{name} is required.");
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength
            ? trimmed
            : throw new DomainException($"{name} is longer than {maxLength} characters.");
    }
}
