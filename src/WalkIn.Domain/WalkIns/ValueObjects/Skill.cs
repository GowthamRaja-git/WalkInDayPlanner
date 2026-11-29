using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.ValueObjects;

/// <summary>A skill tag such as "C#" or "Azure Functions". Compared ignoring case.</summary>
public sealed record Skill
{
    public const int MaxLength = 50;

    public Skill(string name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("Skill name is required.");
        }

        if (trimmed.Length > MaxLength)
        {
            throw new DomainException($"Skill name is longer than {MaxLength} characters.");
        }

        Name = trimmed;
    }

    public string Name { get; }

    // Records compare every property exactly; skills should match regardless of case ("c#" == "C#").
    public bool Equals(Skill? other) =>
        other is not null && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name);

    public override string ToString() => Name;
}
