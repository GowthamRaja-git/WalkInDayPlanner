using Microsoft.EntityFrameworkCore;
using WalkIn.Domain.WalkIns;

namespace WalkIn.Infrastructure.Persistence;

/// <summary>
/// EF Core's DbContext already implements Unit of Work (it tracks changes and
/// SaveChanges writes them in one transaction) and gives a repository per set.
/// Our own IWalkInDriveRepository sits on top, so the Application layer depends
/// on an interface we control, not on EF Core.
/// </summary>
public sealed class WalkInDbContext(DbContextOptions<WalkInDbContext> options) : DbContext(options)
{
    public DbSet<WalkInDrive> WalkInDrives => Set<WalkInDrive>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        // Mapping lives in IEntityTypeConfiguration classes, one per entity, not in the domain classes.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WalkInDbContext).Assembly);
}
