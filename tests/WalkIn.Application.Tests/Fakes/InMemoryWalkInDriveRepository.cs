using WalkIn.Application.Abstractions.Persistence;
using WalkIn.Domain.Common;
using WalkIn.Domain.WalkIns;

namespace WalkIn.Application.Tests.Fakes;

/// <summary>
/// A hand-written fake instead of a mocking library: because the specification
/// can run in memory (IsSatisfiedBy), the fake applies the same rule the database
/// would. Tests then check behaviour ("only open drives come back"), not which
/// methods were called.
/// </summary>
internal sealed class InMemoryWalkInDriveRepository(params WalkInDrive[] drives) : IWalkInDriveRepository
{
    public Task<IReadOnlyList<WalkInDrive>> ListAsync(Specification<WalkInDrive> specification, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<WalkInDrive>>(drives.Where(specification.IsSatisfiedBy).ToList());
}
