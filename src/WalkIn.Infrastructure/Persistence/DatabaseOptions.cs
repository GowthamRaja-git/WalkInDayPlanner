namespace WalkIn.Infrastructure.Persistence;

public enum DatabaseProvider
{
    /// <summary>SQL Server LocalDB on a dev machine; Azure SQL in the cloud (same provider).</summary>
    SqlServer,

    /// <summary>Used by integration tests (in-memory) and on machines without SQL Server.</summary>
    Sqlite,
}

/// <summary>Bound from the "Database" configuration section. The connection string is ConnectionStrings:WalkIn.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public const string ConnectionStringName = "WalkIn";

    public DatabaseProvider Provider { get; set; } = DatabaseProvider.SqlServer;

    /// <summary>Create or migrate the database when the app starts. Local development only.</summary>
    public bool InitializeOnStartup { get; set; }

    /// <summary>Insert demo drives (dated around today) if the table is empty.</summary>
    public bool SeedDemoData { get; set; }
}
