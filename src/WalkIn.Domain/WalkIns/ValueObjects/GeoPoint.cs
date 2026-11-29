using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.ValueObjects;

/// <summary>Latitude/longitude in degrees. Filled by geocoding (Azure Maps) in Phase 8.</summary>
public sealed record GeoPoint
{
    public GeoPoint(double latitude, double longitude)
    {
        if (latitude is < -90 or > 90)
        {
            throw new DomainException($"Latitude {latitude} is outside -90..90.");
        }

        if (longitude is < -180 or > 180)
        {
            throw new DomainException($"Longitude {longitude} is outside -180..180.");
        }

        Latitude = latitude;
        Longitude = longitude;
    }

    public double Latitude { get; }

    public double Longitude { get; }
}
