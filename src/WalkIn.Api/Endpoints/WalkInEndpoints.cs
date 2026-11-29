using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using WalkIn.Application.Abstractions.Messaging;
using WalkIn.Application.WalkIns.GetWalkInsForDay;

namespace WalkIn.Api.Endpoints;

/// <summary>
/// Minimal API endpoints, grouped under /api/walkins. Each endpoint only
/// translates HTTP to a query object, sends it through the mediator, and returns
/// the result. All the logic is in the Application layer.
/// </summary>
public static class WalkInEndpoints
{
    public static IEndpointRouteBuilder MapWalkInEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/walkins").WithTags("Walk-ins");

        group.MapGet("/", GetForDay)
            .WithName("GetWalkInsForDay")
            .WithSummary("Walk-in drives open on a day")
            .WithDescription(
                "date: yyyy-MM-dd, defaults to today (IST). " +
                "q: one or more search phrases (repeat the parameter); defaults to the configured searches.");

        return app;
    }

    // Typed results (Ok<T>) document the response type in OpenAPI and are easy to unit test.
    private static async Task<Ok<WalkInsForDayResult>> GetForDay(
        [FromQuery] DateOnly? date,
        [FromQuery(Name = "q")] string[]? keywords,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWalkInsForDayQuery(date, keywords), cancellationToken);
        return TypedResults.Ok(result);
    }
}
