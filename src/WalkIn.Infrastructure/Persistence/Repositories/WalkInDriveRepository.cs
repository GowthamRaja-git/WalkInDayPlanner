using Microsoft.EntityFrameworkCore;
using WalkIn.Application.Abstractions.Persistence;
using WalkIn.Domain.Common;
using WalkIn.Domain.WalkIns;

namespace WalkIn.Infrastructure.Persistence.Repositories;

internal sealed class WalkInDriveRepository(WalkInDbContext db) : IWalkInDriveRepository
{
    public async Task<IReadOnlyList<WalkInDrive>> ListAsync(
        Specification<WalkInDrive> specification,
        CancellationToken cancellationToken) =>
        // The specification's expression tree becomes the SQL WHERE clause.
        // AsNoTracking: this is a read, so EF Core doesn't need to watch for changes.
        await db.WalkInDrives
            .AsNoTracking()
            .Where(specification.ToExpression())
            .ToListAsync(cancellationToken);
}
