using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.ValueObjects;

/// <summary>
/// The hiring company. A value object for now; it can become its own entity
/// (with a CompanyId) once we track companies across drives, e.g. for trust scores.
/// </summary>
public sealed record Company
{
    public Company(string name, string? website = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Company name is required.");
        }

        Name = name.Trim();
        Website = string.IsNullOrWhiteSpace(website) ? null : website.Trim();
    }

    public string Name { get; }

    public string? Website { get; }
}
