using WalkIn.Domain.Common;
using WalkIn.Domain.WalkIns;
using WalkIn.Domain.WalkIns.Events;
using WalkIn.Domain.WalkIns.ValueObjects;
using WalkIn.Tests.Builders;

namespace WalkIn.Domain.Tests.WalkIns;

public class WalkInDriveTests
{
    private static readonly DateTimeOffset Now = WalkInDriveBuilder.Now;

    private static DateOnly Dec(int day) => new(2026, 12, day);

    [Fact]
    public void A_new_drive_starts_as_a_draft_and_is_not_open()
    {
        var drive = new WalkInDriveBuilder().On(Dec(5)).AsDraft().Build();

        drive.Status.ShouldBe(WalkInStatus.Draft);
        drive.IsOpenOn(Dec(5)).ShouldBeFalse();
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void A_published_multi_day_drive_is_open_on_each_of_its_days(int day, bool expected)
    {
        var drive = new WalkInDriveBuilder().On(Dec(3), Dec(5)).Build();

        drive.IsOpenOn(Dec(day)).ShouldBe(expected);
    }

    [Fact]
    public void A_flagged_drive_is_not_open()
    {
        var drive = new WalkInDriveBuilder().On(Dec(5)).AsFlagged().Build();

        drive.IsOpenOn(Dec(5)).ShouldBeFalse();
        drive.FlagReason.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public void Publishing_raises_a_domain_event()
    {
        var drive = new WalkInDriveBuilder().AsDraft().Build();

        drive.Publish(Now);

        drive.Status.ShouldBe(WalkInStatus.Published);
        drive.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<WalkInPublished>().DriveId.ShouldBe(drive.Id);
    }

    [Fact]
    public void Publishing_twice_is_rejected()
    {
        var drive = new WalkInDriveBuilder().Build();

        Should.Throw<DomainException>(() => drive.Publish(Now));
    }

    [Fact]
    public void A_flagged_drive_can_be_published_again_after_review()
    {
        var drive = new WalkInDriveBuilder().AsFlagged().Build();

        drive.Publish(Now);

        drive.Status.ShouldBe(WalkInStatus.Published);
        drive.FlagReason.ShouldBeNull();
    }

    [Fact]
    public void Cannot_expire_while_the_drive_is_still_running()
    {
        var drive = new WalkInDriveBuilder().On(Dec(3), Dec(5)).Build();

        Should.Throw<DomainException>(() => drive.Expire(Dec(5), Now));
    }

    [Fact]
    public void Expires_after_its_last_day()
    {
        var drive = new WalkInDriveBuilder().On(Dec(3), Dec(5)).Build();

        drive.Expire(Dec(6), Now);

        drive.Status.ShouldBe(WalkInStatus.Expired);
        drive.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<WalkInExpired>();
    }

    [Fact]
    public void An_expired_drive_cannot_be_flagged()
    {
        var drive = new WalkInDriveBuilder().On(Dec(3)).Build();
        drive.Expire(Dec(4), Now);

        Should.Throw<DomainException>(() => drive.Flag("spam", Now));
    }

    [Fact]
    public void Flagging_requires_a_reason()
    {
        var drive = new WalkInDriveBuilder().Build();

        Should.Throw<DomainException>(() => drive.Flag("  ", Now));
    }

    [Fact]
    public void Search_text_is_lower_case_and_covers_title_role_company_and_skills()
    {
        var drive = new WalkInDriveBuilder()
            .WithTitle("Hiring Day")
            .WithRole("Azure Developer")
            .WithCompany("Fabrikam")
            .WithSkills("Blazor", "AKS")
            .Build();

        drive.SearchText.ShouldBe("hiring day azure developer fabrikam blazor aks");
    }

    [Fact]
    public void Duplicate_skills_are_removed_ignoring_case()
    {
        var drive = new WalkInDriveBuilder().WithSkills("C#", "c#", "Azure").Build();

        drive.Skills.Select(s => s.Name).ShouldBe(["C#", "Azure"]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Trust_score_must_be_between_0_and_100(int trustScore) =>
        Should.Throw<DomainException>(() => WalkInDrive.CreateDraft(
            title: ".NET Developer",
            company: new Company("Contoso"),
            role: ".NET Developer",
            skills: [],
            experience: ExperienceRange.Any,
            dates: DateRange.SingleDay(Dec(5)),
            hours: new TimeWindow(new TimeOnly(10, 0), new TimeOnly(11, 0)),
            venue: new Venue("Tidel Park", "Chennai"),
            source: new DriveSource(SourceType.Manual),
            trustScore: trustScore));
}
