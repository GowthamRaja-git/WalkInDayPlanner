namespace WalkIn.Application.Options;

/// <summary>
/// Options pattern: typed settings bound from the "SearchDefaults" section of
/// appsettings.json (or environment variables, or Azure App Configuration later).
/// Code asks for <c>IOptions&lt;SearchDefaultsOptions&gt;</c> instead of reading
/// raw configuration strings.
/// </summary>
public sealed class SearchDefaultsOptions
{
    public const string SectionName = "SearchDefaults";

    /// <summary>Used when the request has no <c>q</c> values. Set in appsettings.json.</summary>
    public string[] Keywords { get; set; } = [];

    /// <summary>Decides what "today" means. Walk-ins are in India, so the default is IST, not server time (UTC on Azure).</summary>
    public string TimeZoneId { get; set; } = "Asia/Kolkata";
}
