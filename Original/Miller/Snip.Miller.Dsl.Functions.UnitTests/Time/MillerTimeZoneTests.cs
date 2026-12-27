namespace Snip.Miller.Dsl.Functions.TimeFunctions;

[TestClass]
public sealed class MillerTimeZoneTests
{
    [TestMethod]
    [DataRow("Asia/Tokyo", 32_400L, "JST", "+0900")]
    [DataRow("Asia/Kathmandu", 20_700L, "+0545", "+0545")]
    [DataRow("Asia/Kolkata", 19_800L, "+0530", "+0530")]
    [DataRow("Africa/Abidjan", 0L, "UTC", "+0000")]
    [DataRow("America/Sao_Paulo", -10_800L, "-03", "-0300")]
    public void OffsetAt_Zone_GivesOffsetAndAbbreviation(string name, long offsetSeconds, string abbreviation, string numericOffset)
    {
        MillerTimeZone zone = new(new FixedTimeZoneLookup().FindTimeZone(name)!);

        MillerZoneOffset offset = zone.OffsetAt(1_500_000_000);

        Assert.AreEqual(offsetSeconds, offset.OffsetSeconds);
        Assert.AreEqual(abbreviation, offset.Abbreviation);
        Assert.AreEqual(numericOffset, offset.NumericOffset);
    }

    [TestMethod]
    [DataRow("Marquesas Time")]
    [DataRow("Mq T")]
    public void OffsetAt_NameIsNoAbbreviationAndOffsetHasMinutesWest_GivesGoNumericForm(string standardName)
    {
        MillerTimeZone zone = new(TimeZoneInfo.CreateCustomTimeZone("Test/West", new TimeSpan(-9, -30, 0), "Test/West", standardName));

        MillerZoneOffset offset = zone.OffsetAt(0);

        Assert.AreEqual("-0930", offset.Abbreviation);
        Assert.AreEqual("-0930", offset.NumericOffset);
    }

    [TestMethod]
    public void OffsetAt_InstantPastYear9999_TakesTheZonesLastAnswer()
    {
        MillerTimeZone zone = new(new FixedTimeZoneLookup().FindTimeZone("America/New_York")!);

        MillerZoneOffset offset = zone.OffsetAt(long.MaxValue);

        Assert.AreEqual(new MillerZoneOffset(-18_000, "EST"), offset);
    }

    [TestMethod]
    [DataRow(1_489_285_800L, null, 1_489_300_200L)]
    [DataRow(1_509_845_400L, null, 1_509_859_800L)]
    [DataRow(1_500_000_000L, "EDT", 1_500_014_400L)]
    [DataRow(1_500_000_000L, "EST", 1_500_000_000L)]
    [DataRow(1_500_000_000L, "UTC", 1_500_000_000L)]
    public void WallToEpochSeconds_WallTime_ChoosesOffsetAsGoDoes(long wallSeconds, string? zoneName, long expected)
    {
        MillerTimeZone zone = new(new FixedTimeZoneLookup().FindTimeZone("America/New_York")!);

        long actual = zone.WallToEpochSeconds(wallSeconds, zoneName);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("Asia/Kolkata", "IST")]
    [DataRow("Africa/Abidjan", "GMT")]
    public void StrftimeLocal_LookupGivesTheAbbreviation_WritesItForPercentZ(string name, string expected)
    {
        MillerFunctionContext context = AbbreviatingContext(null);

        MillerValue actual = TimeFunctionCalls.InvokeValue("strftime_local", context, ["i:1500000000", "s:%Z", "s:" + name]);

        Assert.AreEqual(expected, actual.OutputText);
    }

    [TestMethod]
    public void StrftimeLocal_LocalZoneAndTzUnset_AsksTheLookupByTheZonesName()
    {
        MillerFunctionContext context = AbbreviatingContext(null);

        MillerValue actual = TimeFunctionCalls.InvokeValue("strftime_local", context, ["i:1500000000", "s:%Z", "s:Local"]);

        Assert.AreEqual("MST", actual.OutputText);
    }

    [TestMethod]
    public void OffsetAt_AbbreviationFound_PrefersItToTheZonesName()
    {
        MillerTimeZone zone = new(new FixedTimeZoneLookup().FindTimeZone("Asia/Tokyo")!, (instant, offset) => $"{instant}/{offset}");

        MillerZoneOffset offset = zone.OffsetAt(7);

        Assert.AreEqual("7/32400", offset.Abbreviation);
    }

    private static MillerFunctionContext AbbreviatingContext(string? tz) =>
        new(new PhoenixClock(), new AbbreviatingLookup(), new FakeSystemRunner(), new FakeFileStatusReader()) { TzEnvironmentValue = tz };

    private sealed class PhoenixClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => FixedTimeZoneLookup.Phoenix;
    }

    private sealed class AbbreviatingLookup : IMillerTimeZoneLookup
    {
        public TimeZoneInfo? FindTimeZone(string name) => new FixedTimeZoneLookup().FindTimeZone(name);

        public string? FindAbbreviation(string name, long epochSeconds, long offsetSeconds) => name switch
        {
            "Asia/Kolkata" => "IST",
            "Africa/Abidjan" => "GMT",
            _ => "MST",
        };
    }
}
