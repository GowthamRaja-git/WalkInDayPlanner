using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.ValueObjects;

/// <summary>Where the walk-in happens. <see cref="Location"/> is null until the address is geocoded.</summary>
public sealed record Venue
{
    public Venue(string address, string city, GeoPoint? location = null)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new DomainException("Venue address is required.");
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            throw new DomainException("Venue city is required.");
        }

        Address = address.Trim();
        City = city.Trim();
        Location = location;
    }

    // For EF Core when loading: a nested complex type (Location) can't be a constructor
    // parameter, so EF uses this constructor and sets Location afterwards.
    private Venue(string address, string city)
    {
        Address = address;
        City = city;
    }

    public string Address { get; }

    public string City { get; }

    public GeoPoint? Location { get; }
}
