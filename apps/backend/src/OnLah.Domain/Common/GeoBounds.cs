namespace OnLah.Domain.Common;

/// <summary>
/// A latitude and longitude box that holds every point within a radius of a centre. It is a cheap filter for a
/// database to apply before the exact distance check, so it may be larger than the circle but never smaller.
/// </summary>
public readonly record struct GeoBounds(double MinLatitude, double MaxLatitude, double MinLongitude, double MaxLongitude)
{
    // About 0.1 m, so rounding in the trigonometry can never leave a point on the radius just outside the box.
    private const double PaddingDegrees = 1e-6;

    public static GeoBounds Around(GeoPoint center, double radiusMeters)
    {
        var angular = radiusMeters / GeoPoint.EarthRadiusMeters;
        var latitudeSpan = ToDegrees(angular) + PaddingDegrees;
        var minLatitude = center.Latitude - latitudeSpan;
        var maxLatitude = center.Latitude + latitudeSpan;

        if (minLatitude <= -90 || maxLatitude >= 90)
            return new GeoBounds(Math.Max(minLatitude, -90), Math.Min(maxLatitude, 90), -180, 180);

        var ratio = Math.Sin(angular) / Math.Cos(ToRadians(center.Latitude));
        if (ratio >= 1)
            return new GeoBounds(minLatitude, maxLatitude, -180, 180);

        var longitudeSpan = ToDegrees(Math.Asin(ratio)) + PaddingDegrees;
        var minLongitude = center.Longitude - longitudeSpan;
        var maxLongitude = center.Longitude + longitudeSpan;

        // Wrapping past the antimeridian would need two ranges, so take every longitude instead.
        return minLongitude < -180 || maxLongitude > 180
            ? new GeoBounds(minLatitude, maxLatitude, -180, 180)
            : new GeoBounds(minLatitude, maxLatitude, minLongitude, maxLongitude);
    }

    public bool Contains(GeoPoint point) =>
        point.Latitude >= MinLatitude && point.Latitude <= MaxLatitude
        && point.Longitude >= MinLongitude && point.Longitude <= MaxLongitude;

    private static double ToDegrees(double radians) => radians * 180 / Math.PI;

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
