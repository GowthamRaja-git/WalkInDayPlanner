namespace WalkIn.Domain.WalkIns.ValueObjects;

public enum SourceType
{
    Manual,
    PastedText,
    JobAlertEmail,
    JobApi,
    Telegram,
    CareerPage,
    Community,
}

/// <summary>Where the drive was found, so users can check the original post.</summary>
public sealed record DriveSource(SourceType Type, string? Url = null);
