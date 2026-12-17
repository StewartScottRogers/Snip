using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Strptime;

namespace Snip.Csvkit.Agate.UnitTests.Types.Strptime;

/// <summary>
/// Pins <c>%Z</c> against <c>LocaleTime.__calc_timezone</c> (<c>Lib/_strptime.py</c> lines 322-337)
/// and the <c>Z</c> branch of <c>_strptime</c> (lines 711-724).
/// </summary>
[TestClass]
public sealed class StrptimeLocaleTimeTests
{
    [TestMethod]
    [DataRow("EST", "EDT", true, "EDT", 1, DisplayName = "daylight name is timezone[1]")]
    [DataRow("EST", "EDT", true, "est", 0, DisplayName = "standard name is timezone[0]")]
    [DataRow("X", "X", false, "x", 0, DisplayName = "equal names without daylight time")]
    [DataRow("X", "X", true, "x", -1, DisplayName = "equal names with daylight time are ambiguous, lines 718-721")]
    [DataRow("X", "X", true, "UTC", 0, DisplayName = "utc is never ambiguous")]
    [DataRow("X", "X", true, "gmt", 0, DisplayName = "gmt is never ambiguous")]
    public void Parse_ZoneName_SetsTz(string standardName, string daylightName, bool daylight, string zone, int tz)
    {
        StrptimeLocaleTime locale = new(standardName, daylightName, daylight);

        StrptimeResult result = PythonStrptime.Parse(zone, "%Z", locale);

        Assert.AreEqual(tz, result.Tz);
        Assert.AreEqual(zone, result.TzName);
    }

    [TestMethod]
    public void Parse_DaylightNameWithoutDaylightTime_DoesNotMatch()
    {
        StrptimeLocaleTime locale = new("EST", "EDT", daylight: false);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonStrptime.Parse("EDT", "%Z", locale));

        Assert.AreEqual("time data 'EDT' does not match format '%Z'", error.Message);
    }

    [TestMethod]
    public void ParseDateTime_OffsetAndZoneName_IsAware()
    {
        Assert.AreEqual("1900-01-01 00:00:00+01:00", PythonStrptime.ParseDateTime("+0100 UTC", "%z %Z").ToString());
        Assert.AreEqual("1900-01-01 00:00:00", PythonStrptime.ParseDateTime("GMT", "%Z").ToString());
    }

    [TestMethod]
    public void Utc_Default_HoldsUtcGmtAndNoDaylightZone()
    {
        StrptimeLocaleTime locale = StrptimeLocaleTime.Utc;

        CollectionAssert.AreEqual(new[] { "utc", "gmt", "utc" }, locale.NoSavingZones.ToArray());
        Assert.IsEmpty(locale.SavingZones);
        Assert.AreEqual("UTC", locale.StandardName);
        Assert.AreEqual("UTC", locale.DaylightName);
        Assert.IsFalse(locale.Daylight);
    }

    [TestMethod]
    public void Constructor_NullName_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new StrptimeLocaleTime(null!, "X", daylight: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => new StrptimeLocaleTime("X", null!, daylight: false));
    }

    [TestMethod]
    public void Names_CLocale_AreCalendarsEnglishNames()
    {
        // __calc_weekday and __calc_month, lines 119-132, in the C locale.
        Assert.AreEqual("monday", StrptimeLocaleTime.FullWeekdays[0]);
        Assert.AreEqual("sun", StrptimeLocaleTime.AbbreviatedWeekdays[6]);
        Assert.AreEqual(string.Empty, StrptimeLocaleTime.FullMonths[0]);
        Assert.AreEqual("dec", StrptimeLocaleTime.AbbreviatedMonths[12]);
        CollectionAssert.AreEqual(new[] { "am", "pm" }, StrptimeLocaleTime.AmPm.ToArray());
    }
}
