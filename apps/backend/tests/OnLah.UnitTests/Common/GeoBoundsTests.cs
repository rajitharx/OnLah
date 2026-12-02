using OnLah.Domain.Common;
using Xunit;

namespace OnLah.UnitTests.Common;

public sealed class GeoBoundsTests
{
    private const double EarthRadiusMeters = 6_371_000;

    [Theory]
    [InlineData(0, 103.0, 100)]
    [InlineData(1.392, 103.895, 500)]
    [InlineData(1.392, 103.895, 5000)]
    [InlineData(60, 10.0, 5000)]
    [InlineData(-45, -70.0, 2500)]
    [InlineData(85, 20.0, 5000)]
    public void Around_PointExactlyOnTheRadiusInAnyDirection_IsInsideTheBox(double latitude, double longitude, double radius)
    {
        var center = new GeoPoint(latitude, longitude);

        var bounds = GeoBounds.Around(center, radius);

        for (var bearing = 0; bearing < 360; bearing += 5)
        {
            var edge = Destination(center, bearing, radius);
            Assert.True(bounds.Contains(edge), $"bearing {bearing} fell outside {bounds}");
        }
    }

    [Fact]
    public void Around_SingaporeStop_IsAboutTheRadiusWideInEachDirection()
    {
        var bounds = GeoBounds.Around(new GeoPoint(1.392, 103.895), 500);

        Assert.InRange(bounds.MaxLatitude - bounds.MinLatitude, 0.0089, 0.0091);
        Assert.InRange(bounds.MaxLongitude - bounds.MinLongitude, 0.0089, 0.0091);
    }

    [Fact]
    public void Around_PointInsideTheBoxButOutsideTheCircle_IsStillInTheBox()
    {
        var center = new GeoPoint(1.392, 103.895);
        var bounds = GeoBounds.Around(center, 500);
        var corner = new GeoPoint(bounds.MaxLatitude - 0.0001, bounds.MaxLongitude - 0.0001);

        Assert.True(bounds.Contains(corner));
        Assert.True(center.DistanceMetersTo(corner) > 500);
    }

    [Fact]
    public void Around_NearAPole_CoversEveryLongitude()
    {
        var bounds = GeoBounds.Around(new GeoPoint(89.99, 10), 5000);

        Assert.Equal(-180, bounds.MinLongitude);
        Assert.Equal(180, bounds.MaxLongitude);
        Assert.Equal(90, bounds.MaxLatitude);
    }

    [Theory]
    [InlineData(179.99)]
    [InlineData(-179.99)]
    public void Around_NearTheAntimeridian_CoversEveryLongitude(double longitude)
    {
        var bounds = GeoBounds.Around(new GeoPoint(0, longitude), 5000);

        Assert.Equal(-180, bounds.MinLongitude);
        Assert.Equal(180, bounds.MaxLongitude);
    }

    [Fact]
    public void Contains_PointOutsideInEitherAxis_ReturnsFalse()
    {
        var bounds = new GeoBounds(1.0, 2.0, 103.0, 104.0);

        Assert.True(bounds.Contains(new GeoPoint(1.5, 103.5)));
        Assert.False(bounds.Contains(new GeoPoint(2.5, 103.5)));
        Assert.False(bounds.Contains(new GeoPoint(1.5, 104.5)));
    }

    private static GeoPoint Destination(GeoPoint from, double bearingDegrees, double meters)
    {
        var angular = meters / EarthRadiusMeters;
        var bearing = bearingDegrees * Math.PI / 180;
        var lat1 = from.Latitude * Math.PI / 180;
        var lon1 = from.Longitude * Math.PI / 180;

        var lat2 = Math.Asin(Math.Sin(lat1) * Math.Cos(angular) + Math.Cos(lat1) * Math.Sin(angular) * Math.Cos(bearing));
        var lon2 = lon1 + Math.Atan2(
            Math.Sin(bearing) * Math.Sin(angular) * Math.Cos(lat1),
            Math.Cos(angular) - Math.Sin(lat1) * Math.Sin(lat2));

        return new GeoPoint(lat2 * 180 / Math.PI, lon2 * 180 / Math.PI);
    }
}
