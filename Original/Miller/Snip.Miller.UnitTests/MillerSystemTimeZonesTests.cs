namespace Snip.Miller;

[TestClass]
public sealed class MillerSystemTimeZonesTests
{
    [TestMethod]
    public void FindTimeZone_KnownOrUnknownName_GivesTheZoneOrNull()
    {
        MillerSystemTimeZones zones = new();

        Assert.AreEqual(TimeSpan.Zero, zones.FindTimeZone("UTC")!.BaseUtcOffset);
        Assert.IsNull(zones.FindTimeZone("No/Such_Zone"));
    }
}
