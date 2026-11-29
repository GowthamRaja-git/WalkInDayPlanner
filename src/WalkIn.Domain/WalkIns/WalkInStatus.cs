namespace WalkIn.Domain.WalkIns;

public enum WalkInStatus
{
    /// <summary>Extracted or entered, not yet reviewed. Not shown to users.</summary>
    Draft,

    /// <summary>Visible in day lists.</summary>
    Published,

    /// <summary>Past its last date.</summary>
    Expired,

    /// <summary>Reported or suspected fake; hidden until reviewed.</summary>
    Flagged,
}
