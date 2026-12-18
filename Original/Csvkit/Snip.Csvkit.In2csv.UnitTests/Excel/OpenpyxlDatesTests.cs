using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Excel;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>from_excel</c> and <c>from_ISO8601</c> (<c>openpyxl/utils/datetime.py</c> lines 41-110).</summary>
[TestClass]
public sealed class OpenpyxlDatesTests
{
    [TestMethod]
    [DataRow(0.5, "12:00:00", DisplayName = "A fraction of a day is a time (line 104)")]
    [DataRow(0.0, "00:00:00", DisplayName = "Zero is midnight")]
    [DataRow(-0.25, "1899-12-29 18:00:00", DisplayName = "A negative serial: divmod's fraction is positive")]
    [DataRow(30.0, "1900-01-30 00:00:00", DisplayName = "Below 60, one day more for Excel's 1900 leap day (line 107)")]
    [DataRow(44927.75, "2023-01-01 18:00:00", DisplayName = "A date and time")]
    [DataRow(0.999999999999, "1900-01-01 00:00:00", DisplayName = "A fraction that rounds to a whole day is not a time")]
    public void FromExcel_WindowsEpoch_IsPythonsValue(double serial, string expected)
    {
        Assert.AreEqual(expected, In2csvValueStr.Str(OpenpyxlDates.FromExcel(serial, OpenpyxlDates.WindowsEpoch, asTimeDelta: false)));
    }

    [TestMethod]
    public void FromExcel_MacEpoch_HasNoLeapDayCorrection()
    {
        Assert.AreEqual("1904-01-31 00:00:00", In2csvValueStr.Str(OpenpyxlDates.FromExcel(30, OpenpyxlDates.MacEpoch, asTimeDelta: false)));
    }

    [TestMethod]
    [DataRow(1.5, "1 day, 12:00:00", DisplayName = "Days and a fraction")]
    [DataRow(0.0000001, "0:00:00.009000", DisplayName = "Microseconds rounded to milliseconds (lines 97-101)")]
    [DataRow(-0.5, "-1 day, 12:00:00", DisplayName = "A negative duration")]
    public void FromExcel_TimeDelta_IsPythonsTimedelta(double serial, string expected)
    {
        Assert.AreEqual(expected, In2csvValueStr.Str(OpenpyxlDates.FromExcel(serial, OpenpyxlDates.WindowsEpoch, asTimeDelta: true)));
    }

    [TestMethod]
    [DataRow(double.NaN, false, DisplayName = "NaN: round() raises ValueError")]
    [DataRow(double.PositiveInfinity, true, DisplayName = "Infinity")]
    [DataRow(1e10, false, DisplayName = "Past year 9999: OverflowError")]
    [DataRow(-1e10, false, DisplayName = "Before year 1")]
    [DataRow(1e10, true, DisplayName = "More days than a timedelta holds")]
    [DataRow(1e13, true, DisplayName = "Far more days than a timedelta holds")]
    public void FromExcel_OutOfRange_IsNull(double serial, bool asTimeDelta)
    {
        Assert.IsNull(OpenpyxlDates.FromExcel(serial, OpenpyxlDates.WindowsEpoch, asTimeDelta));
    }

    [TestMethod]
    [DataRow("2023-01-02", typeof(PythonDate), "2023-01-02", DisplayName = "A date")]
    [DataRow("10:20:30.5", typeof(PythonTime), "10:20:30.500000", DisplayName = "A time with a fraction")]
    [DataRow("10:20", typeof(PythonTime), "10:20:00", DisplayName = "A time without seconds")]
    [DataRow("2023-01-02T03:04:05Z", typeof(PythonDateTime), "2023-01-02 03:04:05", DisplayName = "A date and time")]
    [DataRow("PT1H30M2.5S", typeof(PythonTimeDelta), "1:30:02.500000", DisplayName = "A duration")]
    [DataRow("PT2M", typeof(PythonTimeDelta), "0:02:00", DisplayName = "A duration in minutes")]
    public void FromIso8601_Text_IsItsValue(string text, Type expectedType, string expected)
    {
        object value = OpenpyxlDates.FromIso8601(text);

        Assert.IsInstanceOfType(value, expectedType);
        Assert.AreEqual(expected, In2csvValueStr.Str(value));
    }

    [TestMethod]
    [DataRow("junk", "Invalid datetime value junk", DisplayName = "Neither (line 77)")]
    [DataRow("0000-01-01", "year 0 is out of range", DisplayName = "Year 0")]
    [DataRow("2023-13-01", "month must be in 1..12", DisplayName = "Month 13")]
    [DataRow("2023-02-30", "day is out of range for month", DisplayName = "February 30")]
    [DataRow("2023-02-00", "day is out of range for month", DisplayName = "Day 0")]
    [DataRow("25:00", "hour must be in 0..23", DisplayName = "Hour 25")]
    [DataRow("10:61", "minute must be in 0..59", DisplayName = "Minute 61")]
    [DataRow("2023-01-01T10:10:61", "second must be in 0..59", DisplayName = "Second 61 in a datetime")]
    public void FromIso8601_Invalid_RaisesValueError(string text, string expected)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => OpenpyxlDates.FromIso8601(text));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(expected, error.Message);
    }
}
