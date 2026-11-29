using WalkIn.Domain.Common;
using WalkIn.Domain.WalkIns;

namespace WalkIn.Application.Abstractions.Persistence;

/// <summary>
/// Repository pattern, and a "port" in Clean Architecture terms: the Application
/// layer says what it needs ("give me the drives matching this rule"), and
/// Infrastructure supplies the EF Core implementation. Handlers can then be tested
/// with an in-memory fake, and the database can change without touching use cases.
/// </summary>
public interface IWalkInDriveRepository
{
    Task<IReadOnlyList<WalkInDrive>> ListAsync(Specification<WalkInDrive> specification, CancellationToken cancellationToken);
}
