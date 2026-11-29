using Microsoft.Extensions.Time.Testing;
using WalkIn.Application.Options;
using WalkIn.Application.Tests.Fakes;
using WalkIn.Application.WalkIns.GetWalkInsForDay;
using WalkIn.Domain.WalkIns;
using WalkIn.Tests.Builders;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace WalkIn.Application.Tests.WalkIns;

public class GetWalkInsForDayHandlerTests
{
    private static readonly string[] DefaultKeywords = [".NET Developer", "Azure .NET Developer"];

    private static DateOnly Dec(int day) => new(2026, 12, day);

    private static GetWalkInsForDayHandler CreateHandler(
        WalkInDrive[] drives,
        DateTimeOffset? utcNow = null) =>
        new(
            new InMemoryWalkInDriveRepository(drives),
            MsOptions.Create(new SearchDefaultsOptions { Keywords = DefaultKeywords, TimeZoneId = "Asia/Kolkata" }),
            new FakeTimeProvider(utcNow ?? new DateTimeOffset(2026, 12, 5, 6, 0, 0, TimeSpan.Zero)));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_only_published_drives_open_on_the_day_that_match_a_search()
    {
        var match = new WalkInDriveBuilder().WithTitle("Contoso .NET Developer").On(Dec(5)).Build();
        var multiDay = new WalkInDriveBuilder().WithTitle("Fabrikam Azure .NET Developer").On(Dec(3), Dec(6)).Build();
        var otherDay = new WalkInDriveBuilder().WithTitle("Tomorrow .NET Developer").On(Dec(6)).Build();
        var draft = new WalkInDriveBuilder().WithTitle("Draft .NET Developer").On(Dec(5)).AsDraft().Build();
        var flagged = new WalkInDriveBuilder().WithTitle("Fee .NET Developer").On(Dec(5)).AsFlagged().Build();
        var otherRole = new WalkInDriveBuilder().WithTitle("Java Walk-in").WithRole("Java Developer").WithSkills("Java").On(Dec(5)).Build();

        var result = await CreateHandler([match, multiDay, otherDay, draft, flagged, otherRole])
            .Handle(new GetWalkInsForDayQuery(Dec(5)), Ct);

        result.Items.Select(i => i.Title).ShouldBe(["Contoso .NET Developer", "Fabrikam Azure .NET Developer"], ignoreOrder: true);
    }

    [Fact]
    public async Task Uses_the_default_searches_when_none_are_given()
    {
        var result = await CreateHandler([]).Handle(new GetWalkInsForDayQuery(Dec(5)), Ct);

        result.Keywords.ShouldBe(DefaultKeywords);
    }

    [Fact]
    public async Task Given_searches_replace_the_defaults()
    {
        var blazor = new WalkInDriveBuilder().WithTitle("UI Walk-in").WithRole("Frontend").WithSkills("Blazor").On(Dec(5)).Build();
        var dotnet = new WalkInDriveBuilder().WithTitle(".NET Developer").On(Dec(5)).Build();

        var result = await CreateHandler([blazor, dotnet])
            .Handle(new GetWalkInsForDayQuery(Dec(5), ["  Blazor ", "", "blazor"]), Ct);

        result.Keywords.ShouldBe(["Blazor"]);
        result.Items.ShouldHaveSingleItem().Title.ShouldBe("UI Walk-in");
    }

    [Fact]
    public async Task Today_means_today_in_India_not_UTC()
    {
        // 20:00 UTC on 4 Dec is 01:30 IST on 5 Dec.
        var lateEveningUtc = new DateTimeOffset(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
        var drive = new WalkInDriveBuilder().On(Dec(5)).Build();

        var result = await CreateHandler([drive], lateEveningUtc).Handle(new GetWalkInsForDayQuery(), Ct);

        result.Date.ShouldBe(Dec(5));
        result.Items.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Orders_drives_by_start_time_then_company()
    {
        var late = new WalkInDriveBuilder().WithCompany("Adventure Works").From(14, 17).On(Dec(5)).Build();
        var earlyB = new WalkInDriveBuilder().WithCompany("Northwind").From(9, 12).On(Dec(5)).Build();
        var earlyA = new WalkInDriveBuilder().WithCompany("Contoso").From(9, 11).On(Dec(5)).Build();

        var result = await CreateHandler([late, earlyB, earlyA]).Handle(new GetWalkInsForDayQuery(Dec(5)), Ct);

        result.Items.Select(i => i.Company).ShouldBe(["Contoso", "Northwind", "Adventure Works"]);
    }

    [Fact]
    public async Task Maps_the_drive_to_a_flat_summary()
    {
        var drive = new WalkInDriveBuilder().WithSkills("C#", "Azure").On(Dec(4), Dec(6)).From(10, 13).Build();

        var item = (await CreateHandler([drive]).Handle(new GetWalkInsForDayQuery(Dec(5)), Ct)).Items.ShouldHaveSingleItem();

        item.Id.ShouldBe(drive.Id.Value);
        item.Skills.ShouldBe(["C#", "Azure"]);
        item.FromDate.ShouldBe(Dec(4));
        item.ToDate.ShouldBe(Dec(6));
        item.StartTime.ShouldBe(new TimeOnly(10, 0));
        item.City.ShouldBe("Chennai");
        item.SourceUrl.ShouldBe("https://example.com/post/1");
    }
}
