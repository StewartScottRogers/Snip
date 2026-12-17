using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.IsoDate;

namespace Snip.Csvkit.Agate.UnitTests.Types.IsoDate;

/// <summary>
/// Pins isodate 0.7.2's <c>parse_time</c> (<c>isotime.py</c> lines 73-145), whose fractions go through
/// <c>Decimal</c> arithmetic in the default 28-digit, <c>ROUND_HALF_EVEN</c> context.
/// </summary>
[TestClass]
public sealed class IsoTimeTests
{
    /// <summary>
    /// Lines 105-118 floor seconds to microseconds; lines 119-131 spread a minute fraction and floor;
    /// lines 134-144 spread an hour fraction and round the microseconds half to even with
    /// <c>to_integral()</c> (4.5 to 4, 13.5 to 14, 3.6 to 4).
    /// </summary>
    /// <param name="text">The ISO 8601 time.</param>
    /// <param name="hour">The hour.</param>
    /// <param name="minute">The minute.</param>
    /// <param name="second">The second.</param>
    /// <param name="microsecond">The microsecond.</param>
    [TestMethod]
    [DataRow("05:06:07.9999999", 5, 6, 7, 999_999)]
    [DataRow("05:06:07.0", 5, 6, 7, 0)]
    [DataRow("05:06.0", 5, 6, 0, 0)]
    [DataRow("12:30.12345678901234567890123456789", 12, 30, 7, 407_407)]
    [DataRow("10.00000000125", 10, 0, 0, 4)]
    [DataRow("10.00000000375", 10, 0, 0, 14)]
    [DataRow("10.000000001", 10, 0, 0, 4)]
    [DataRow("10", 10, 0, 0, 0)]
    public void ParseTime_Fraction_SpreadsAsDecimalDoes(string text, int hour, int minute, int second, int microsecond)
    {
        Assert.AreEqual(new IsoTimeOfDay(hour, minute, second, microsecond, null), IsoTime.ParseTime(text));
    }

    /// <summary>Lines 99-104 build the tzinfo with no limit on its hours, which <c>time()</c> does not check.</summary>
    [TestMethod]
    public void ParseTime_LargeOffset_IsKept()
    {
        Assert.AreEqual(new IsoTimeOfDay(5, 0, 0, 0, TimeSpan.FromHours(99)), IsoTime.ParseTime("05+99"));
        Assert.AreEqual(new IsoTimeOfDay(5, 0, 0, 0, TimeSpan.Zero), IsoTime.ParseTime("T05Z"));
    }

    /// <summary>
    /// A minute fraction of 29 nines rounds to 1 at 28 digits, giving second 60; an hour fraction of
    /// ten nines gives 999999.64 microseconds, which rounds to 1000000. <c>time()</c> refuses both
    /// (<c>_datetimemodule.c</c> lines 684-690).
    /// </summary>
    /// <param name="text">The ISO 8601 time.</param>
    /// <param name="message">The <c>ValueError</c> message.</param>
    [TestMethod]
    [DataRow("10:30.99999999999999999999999999999", "second must be in 0..59, not 60")]
    [DataRow("10.9999999999", "microsecond must be in 0..999999, not 1000000")]
    public void ParseTime_FractionRoundsUp_RaisesValueError(string text, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => IsoTime.ParseTime(text));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }
}
