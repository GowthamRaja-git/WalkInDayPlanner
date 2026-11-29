using WalkIn.Domain.WalkIns;
using WalkIn.Domain.WalkIns.ValueObjects;

namespace WalkIn.Tests.Builders;

/// <summary>
/// Test Data Builder (a form of the Builder pattern): every test starts from a
/// valid published drive and changes only what that test is about, e.g.
/// <c>new WalkInDriveBuilder().On(Dec(3), Dec(5)).Build()</c>.
/// Tests stay short, and adding a required field changes only this file.
/// </summary>
public sealed class WalkInDriveBuilder
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private string _title = ".NET Developer Walk-in";
    private string _role = ".NET Developer";
    private string _company = "Contoso";
    private string[] _skills = ["C#", "ASP.NET Core"];
    private DateRange _dates = DateRange.SingleDay(new DateOnly(2026, 12, 5));
    private TimeWindow _hours = new(new TimeOnly(10, 0), new TimeOnly(13, 0));
    private WalkInStatus _status = WalkInStatus.Published;

    public WalkInDriveBuilder WithTitle(string title)
    {
        _title = title;
        return this;
    }

    public WalkInDriveBuilder WithRole(string role)
    {
        _role = role;
        return this;
    }

    public WalkInDriveBuilder WithCompany(string company)
    {
        _company = company;
        return this;
    }

    public WalkInDriveBuilder WithSkills(params string[] skills)
    {
        _skills = skills;
        return this;
    }

    public WalkInDriveBuilder On(DateOnly from, DateOnly? to = null)
    {
        _dates = new DateRange(from, to ?? from);
        return this;
    }

    public WalkInDriveBuilder From(int startHour, int endHour)
    {
        _hours = new TimeWindow(new TimeOnly(startHour, 0), new TimeOnly(endHour, 0));
        return this;
    }

    public WalkInDriveBuilder AsDraft()
    {
        _status = WalkInStatus.Draft;
        return this;
    }

    public WalkInDriveBuilder AsFlagged()
    {
        _status = WalkInStatus.Flagged;
        return this;
    }

    public WalkInDrive Build()
    {
        var drive = WalkInDrive.CreateDraft(
            _title,
            new Company(_company),
            _role,
            _skills.Select(s => new Skill(s)),
            new ExperienceRange(2, 6),
            _dates,
            _hours,
            new Venue("Tidel Park, Taramani", "Chennai"),
            new DriveSource(SourceType.Manual, "https://example.com/post/1"),
            trustScore: 50);

        if (_status is WalkInStatus.Published or WalkInStatus.Flagged)
        {
            drive.Publish(Now);
        }

        if (_status == WalkInStatus.Flagged)
        {
            drive.Flag("Suspicious registration fee.", Now);
        }

        drive.ClearDomainEvents();
        return drive;
    }
}
