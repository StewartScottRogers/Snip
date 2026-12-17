using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>
/// Pins CPython 3.14's <c>Lib/_pydatetime.py</c> <c>datetime.isoformat</c> and <c>datetime.__str__</c>, with
/// <c>_format_time</c> and <c>_format_offset</c>.
/// </summary>
[TestClass]
public sealed class PythonDateTimeTests
{
    /// <summary>A naive datetime: <c>isoformat()</c> uses <c>T</c>, <c>str()</c> a space, microseconds only when non-zero.</summary>
    [TestMethod]
    public void IsoFormat_Naive_HasNoOffset()
    {
        PythonDateTime whole = new(new DateTime(2024, 3, 4, 5, 6, 7), null);
        PythonDateTime fraction = new(new DateTime(2024, 3, 4, 5, 6, 7).AddTicks(1_234_565), null);

        Assert.AreEqual("2024-03-04T05:06:07", whole.IsoFormat());
        Assert.AreEqual("2024-03-04 05:06:07", whole.ToString());
        Assert.AreEqual("2024-03-04T05:06:07.123456", fraction.IsoFormat());
        Assert.AreEqual("2024-03-04 05:06:07.123456", fraction.ToString());
        Assert.IsNull(whole.UtcOffset);
    }

    /// <summary><c>_format_offset</c>: a sign and <c>HH:MM</c>, then <c>:SS</c> and <c>.ffffff</c> only when present.</summary>
    [TestMethod]
    [DataRow(0L, "2024-03-04T05:06:07+00:00")]
    [DataRow(198_000_000_000L, "2024-03-04T05:06:07+05:30")]
    [DataRow(-288_000_000_000L, "2024-03-04T05:06:07-08:00")]
    [DataRow(37_230_000_000L, "2024-03-04T05:06:07+01:02:03")]
    [DataRow(10_000_050L, "2024-03-04T05:06:07+00:00:01.000005")]
    [DataRow(-10L, "2024-03-04T05:06:07-00:00:00.000001")]
    public void IsoFormat_WithUtcOffset_FormatsTheOffset(long offsetTicks, string expected)
    {
        PythonDateTime value = new(new DateTime(2024, 3, 4, 5, 6, 7), new TimeSpan(offsetTicks));

        Assert.AreEqual(expected, value.IsoFormat());
        Assert.AreEqual(expected.Replace('T', ' '), value.ToString());
    }

    [TestMethod]
    public void Constructor_OffsetOfADay_IsRefused()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PythonDateTime(DateTime.MinValue, TimeSpan.FromDays(-1)));
    }
}
