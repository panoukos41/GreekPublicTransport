using GPT.Primitives;

namespace GPT.Tests.Primitives;

/// <summary>
/// A <see cref="GeoLocation"/> is created only from coordinates in range.
/// </summary>
public sealed class GeoLocationTests
{
    [Test]
    [Arguments(23.73, 37.98)]
    [Arguments(-180, -90)]
    [Arguments(180, 90)]
    public async Task Coordinates_in_range_make_a_location(double longitude, double latitude)
    {
        await Assert.That(GeoLocation.TryCreate(longitude, latitude, out var location)).IsTrue();
        await Assert.That(location).IsEqualTo(new GeoLocation(longitude, latitude));
    }

    [Test]
    [Arguments(180.1, 0)]
    [Arguments(0, -90.1)]
    [Arguments(double.NaN, 0)]
    public async Task Coordinates_out_of_range_make_none(double longitude, double latitude)
    {
        await Assert.That(GeoLocation.TryCreate(longitude, latitude, out _)).IsFalse();
    }
}
