using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Strptime;

namespace Snip.Csvkit.Agate.UnitTests.Types.Strptime;

/// <summary>
/// Pins the ranges <c>Modules/_datetimemodule.c</c> checks that <c>strptime</c> cannot reach:
/// <c>check_date_args</c> (lines 648-668) and <c>iso_to_ymd</c> (lines 589-622).
/// </summary>
[TestClass]
public sealed class StrptimeCalendarTests
{
    [TestMethod]
    [DataRow(10000, 1, 1, "year must be in 1..9999, not 10000")]
    [DataRow(2024, 0, 1, "month must be in 1..12, not 0")]
    [DataRow(2024, 13, 1, "month must be in 1..12, not 13")]
    [DataRow(2024, 1, 0, "day 0 must be in range 1..31 for month 1 in year 2024")]
    public void Date_OutOfRange_RaisesValueError(int year, int month, int day, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => StrptimeCalendar.Date(year, month, day));

        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void FromIsoCalendar_YearPast9999_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => StrptimeCalendar.FromIsoCalendar(10000, 1, 1));

        Assert.AreEqual("year must be in 1..9999, not 10000", error.Message);
    }

    [TestMethod]
    [DataRow(0, true)]
    [DataRow(1900, false)]
    [DataRow(2000, true)]
    [DataRow(2023, false)]
    [DataRow(2024, true)]
    public void IsLeap_Year_MatchesCalendarIsleap(int year, bool leap)
    {
        Assert.AreEqual(leap, StrptimeCalendar.IsLeap(year));
    }
}
