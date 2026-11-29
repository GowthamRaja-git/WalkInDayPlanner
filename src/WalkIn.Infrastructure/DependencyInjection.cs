using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WalkIn.Application.Abstractions.Persistence;
using WalkIn.Application.Options;
using WalkIn.Infrastructure.Persistence;
using WalkIn.Infrastructure.Persistence.Repositories;
using WalkIn.Infrastructure.Persistence.Seeding;

namespace WalkIn.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        // Settings are read inside the lambda (when the first DbContext is created), not here.
        // That way configuration added later, e.g. by integration tests, is still used.
        services.AddDbContext<WalkInDbContext>((serviceProvider, options) =>
        {
            var database = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString(DatabaseOptions.ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"Connection string '{DatabaseOptions.ConnectionStringName}' is missing.");

            _ = database.Provider switch
            {
                // Retry on transient errors: rare on LocalDB, common on Azure SQL (e.g. serverless resume).
                DatabaseProvider.SqlServer => options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()),
                DatabaseProvider.Sqlite => options.UseSqlite(connectionString),
                _ => throw new InvalidOperationException($"Unknown database provider '{database.Provider}'."),
            };
        });

        services.AddScoped<IWalkInDriveRepository, WalkInDriveRepository>();

        return services;
    }

    /// <summary>
    /// Local development convenience: apply migrations (SQL Server) or create the
    /// schema (SQLite), then seed demo data. In Azure, migrations run from the
    /// deployment pipeline instead (Phase 4), not when the app starts.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (!options.InitializeOnStartup)
        {
            return;
        }

        var db = scope.ServiceProvider.GetRequiredService<WalkInDbContext>();
        if (options.Provider == DatabaseProvider.SqlServer)
        {
            await db.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            // Migrations are generated for SQL Server; SQLite gets its schema straight from the model.
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }

        if (options.SeedDemoData)
        {
            var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                scope.ServiceProvider.GetRequiredService<IOptions<SearchDefaultsOptions>>().Value.TimeZoneId);
            var now = clock.GetUtcNow();
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);

            await DemoDataSeeder.SeedAsync(db, today, now, cancellationToken);
        }
    }
}
