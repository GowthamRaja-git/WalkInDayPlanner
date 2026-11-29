using System.Net;
using System.Net.Http.Json;
using WalkIn.Application.WalkIns.GetWalkInsForDay;
using static WalkIn.Api.IntegrationTests.WalkInApiFactory;

namespace WalkIn.Api.IntegrationTests;

public class GetWalkInsEndpointTests(WalkInApiFactory factory) : IClassFixture<WalkInApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<WalkInsForDayResult> GetAsync(string url)
    {
        var response = await _client.GetAsync(url, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<WalkInsForDayResult>(Ct))!;
    }

    [Fact]
    public async Task Without_parameters_returns_todays_drives_for_the_default_searches()
    {
        var result = await GetAsync("/api/walkins");

        result.Date.ShouldBe(Mar(5));
        result.Keywords.ShouldBe([".NET Developer", "Azure .NET Developer"]);
        // Sorted by start time: Fabrikam 09:00, Contoso 11:00. Java, draft and flagged drives are excluded.
        result.Items.Select(i => i.Company).ShouldBe(["Fabrikam", "Contoso"]);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 1)]
    [InlineData(7, 0)]
    public async Task A_multi_day_drive_is_listed_on_each_of_its_days(int day, int expected)
    {
        var result = await GetAsync($"/api/walkins?date={Mar(day):yyyy-MM-dd}&q=Azure Functions");

        result.Items.Count.ShouldBe(expected);
    }

    [Fact]
    public async Task Query_parameters_override_the_date_and_searches()
    {
        var result = await GetAsync("/api/walkins?date=2030-03-06&q=Blazor");

        result.Date.ShouldBe(Mar(6));
        result.Keywords.ShouldBe(["Blazor"]);
        result.Items.ShouldHaveSingleItem().Title.ShouldBe("UI Engineer – Northwind");
    }

    [Fact]
    public async Task Repeated_q_parameters_match_any_search()
    {
        var result = await GetAsync("/api/walkins?date=2030-03-05&q=java&q=CONTOSO");

        result.Items.Select(i => i.Company).ShouldBe(["Contoso", "Tailspin"], ignoreOrder: true);
    }

    [Fact]
    public async Task Returns_the_drive_details_as_json()
    {
        var item = (await GetAsync("/api/walkins?date=2030-03-05&q=Fabrikam")).Items.ShouldHaveSingleItem();

        item.Skills.ShouldBe(["Azure Functions", "C#"]);
        item.FromDate.ShouldBe(Mar(4));
        item.ToDate.ShouldBe(Mar(6));
        item.StartTime.ShouldBe(new TimeOnly(9, 0));
        item.EndTime.ShouldBe(new TimeOnly(12, 0));
        item.City.ShouldBe("Chennai");
    }

    [Fact]
    public async Task An_invalid_date_is_a_400_problem_details_response()
    {
        var response = await _client.GetAsync("/api/walkins?date=not-a-date", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }
}
