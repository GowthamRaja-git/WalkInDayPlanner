using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using WalkIn.Domain.WalkIns;
using WalkIn.Infrastructure.Persistence;
using WalkIn.Tests.Builders;

namespace WalkIn.Api.IntegrationTests;

/// <summary>
/// Runs the real API in memory (WebApplicationFactory): real routing, model
/// binding, DI, mediator, EF Core and SQL, with no network or deployed server.
///
/// Database: a shared in-memory SQLite database, so tests run anywhere with no
/// SQL Server or Docker (including the Linux CI runner). In-memory SQLite lives
/// only while a connection is open, so this class holds one open for the whole run.
/// Once Docker is installed, Testcontainers can run the same tests against real SQL Server.
/// </summary>
public sealed class WalkInApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>"Now" for the API under test: 10:00 IST on Tue 5 Mar 2030.</summary>
    public static readonly DateTimeOffset UtcNow = new(2030, 3, 5, 4, 30, 0, TimeSpan.Zero);

    private readonly string _connectionString = $"Data Source=walkin-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private SqliteConnection? _keepAlive;

    public static DateOnly Mar(int day) => new(2030, 3, day);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:WalkIn"] = _connectionString,
                ["Database:Provider"] = nameof(DatabaseProvider.Sqlite),
                ["Database:InitializeOnStartup"] = "true",
                ["Database:SeedDemoData"] = "false",
            }));

        // Fix the clock so "today" is the same on every run.
        builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FakeTimeProvider(UtcNow))));
    }

    public async ValueTask InitializeAsync()
    {
        _keepAlive = new SqliteConnection(_connectionString);
        await _keepAlive.OpenAsync();

        // Touching Services starts the app, which creates the schema (InitializeOnStartup).
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WalkInDbContext>();
        db.WalkInDrives.AddRange(TestDrives());
        await db.SaveChangesAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_keepAlive is not null)
        {
            await _keepAlive.DisposeAsync();
        }
    }

    private static IEnumerable<WalkInDrive> TestDrives() =>
    [
        new WalkInDriveBuilder().WithTitle(".NET Developer – Contoso").WithCompany("Contoso").From(11, 14).On(Mar(5)).Build(),
        new WalkInDriveBuilder().WithTitle("Azure .NET Developer – Fabrikam").WithCompany("Fabrikam")
            .WithRole("Azure Developer").WithSkills("Azure Functions", "C#").From(9, 12).On(Mar(4), Mar(6)).Build(),
        new WalkInDriveBuilder().WithTitle("UI Engineer – Northwind").WithCompany("Northwind")
            .WithRole("Frontend Developer").WithSkills("Blazor", "CSS").On(Mar(6)).Build(),
        new WalkInDriveBuilder().WithTitle("Java Developer – Tailspin").WithCompany("Tailspin")
            .WithRole("Java Developer").WithSkills("Java", "Spring").On(Mar(5)).Build(),
        new WalkInDriveBuilder().WithTitle(".NET Developer – draft").On(Mar(5)).AsDraft().Build(),
        new WalkInDriveBuilder().WithTitle(".NET Developer – flagged").On(Mar(5)).AsFlagged().Build(),
    ];
}
