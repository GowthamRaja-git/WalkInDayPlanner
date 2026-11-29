using WalkIn.Api.Endpoints;
using WalkIn.Application;
using WalkIn.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

// Errors are returned as RFC 9457 ProblemDetails JSON instead of plain text or HTML.
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // A malformed query string (e.g. date=notadate) is the caller's mistake: return its 400, not a 500.
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    // OpenAPI document at /openapi/v1.json (try it with WalkIn.Api.http).
    app.MapOpenApi();
}

app.MapWalkInEndpoints();

await app.Services.InitializeDatabaseAsync();

await app.RunAsync();

/// <summary>Lets the integration tests' WebApplicationFactory&lt;Program&gt; find the entry point.</summary>
public partial class Program;
