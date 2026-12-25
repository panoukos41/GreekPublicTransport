using GPT.Primitives;

namespace GPT.Tests.Primitives;

/// <summary>
/// A <see cref="Location"/> is written as a path and read back from it.
/// </summary>
public sealed class LocationTests
{
    [Test]
    [Arguments("oasa/lines")]
    [Arguments("oasa/lines/021")]
    [Arguments("oasa/stops/240092")]
    [Arguments("settings")]
    public async Task A_path_reads_back_to_itself(string path)
    {
        await Assert.That(Location.Parse(path).ToString()).IsEqualTo(path);
    }

    [Test]
    public async Task A_path_reads_to_its_case()
    {
        await Assert.That(Location.Parse("oasa/lines")).IsEqualTo(new Location.Oasa.Lines());
        await Assert.That(Location.Parse("oasa/lines/021")).IsEqualTo(new Location.Oasa.Lines("021"));
        await Assert.That(Location.Parse("oasa/stops/240092")).IsEqualTo(new Location.Oasa.Stops("240092"));
        await Assert.That(Location.Parse("settings")).IsEqualTo(Location.Settings.Value);
    }

    [Test]
    [Arguments("")]
    [Arguments("oasa")]
    [Arguments("oasa/stops")]
    [Arguments("oasa/stops/")]
    [Arguments("oasa/lines/021/extra")]
    [Arguments("athens/stops/1")]
    public async Task An_unknown_path_is_not_a_location(string path)
    {
        await Assert.That(Location.TryParse(path, out _)).IsFalse();
    }
}
