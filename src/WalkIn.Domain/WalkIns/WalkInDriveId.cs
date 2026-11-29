namespace WalkIn.Domain.WalkIns;

/// <summary>
/// Strongly-typed id: a WalkInDriveId can't be passed where a UserId is expected,
/// which a plain Guid would allow. Version 7 Guids are time-ordered, so they make
/// a better clustered index in SQL Server than random Guids.
/// </summary>
public readonly record struct WalkInDriveId(Guid Value)
{
    public static WalkInDriveId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
