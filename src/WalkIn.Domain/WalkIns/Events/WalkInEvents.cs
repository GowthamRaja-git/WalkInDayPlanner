using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.Events;

public sealed record WalkInPublished(WalkInDriveId DriveId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record WalkInExpired(WalkInDriveId DriveId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record WalkInFlagged(WalkInDriveId DriveId, string Reason, DateTimeOffset OccurredAt) : IDomainEvent;
