namespace WalkIn.Domain.Common;

/// <summary>
/// Thrown when code tries to break a business rule (an invariant), for example a
/// date range that ends before it starts. Expected, user-facing failures
/// ("this drive has expired") will use a Result type in a later phase instead.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
