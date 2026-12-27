namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>The local-time functions with a zone of a time-zone database the run was told of.</summary>
[TestClass]
public sealed class DatabaseTimeZoneTests
{
    [TestMethod]
    public void OffsetAt_DatabaseZone_GivesItsOffsetAndName()
    {
        MillerTimeZone zone = new(epochSeconds => (32_400 + epochSeconds, "JST"));

        Assert.AreEqual(new MillerZoneOffset(32_401, "JST"), zone.OffsetAt(1));
    }

    [TestMethod]
    public void Named_ZoneInTheDatabase_GoesBeforeTheSystemsZone()
    {
        MillerFunctionContext context = new(TimeProvider.System, new DatabaseLookup(), new FakeSystemRunner(), new FakeFileStatusReader());

        Assert.AreEqual("XYZ", LocalTimeZones.Named(context, "Asia/Tokyo")!.OffsetAt(0).Abbreviation);
    }

    private sealed class DatabaseLookup : IMillerTimeZoneLookup
    {
        public TimeZoneInfo? FindTimeZone(string name) => throw new AssertFailedException("The database has the zone.");

        public Func<long, (long OffsetSeconds, string Abbreviation)>? FindDatabaseZone(string name) => _ => (60, "XYZ");
    }
}
