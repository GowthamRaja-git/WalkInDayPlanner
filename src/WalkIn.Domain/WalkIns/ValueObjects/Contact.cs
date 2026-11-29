namespace WalkIn.Domain.WalkIns.ValueObjects;

/// <summary>HR contact from the post. Every part is optional because many posts leave them out.</summary>
public sealed record Contact(string? Name = null, string? Phone = null, string? Email = null)
{
    public static Contact None { get; } = new();
}
