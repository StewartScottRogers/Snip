using Snip.Csvkit.In2csv.Excel;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>is_date_format</c> and <c>is_timedelta_format</c> (<c>openpyxl/styles/numbers.py</c>).</summary>
[TestClass]
public sealed class OpenpyxlNumberFormatsTests
{
    [TestMethod]
    [DataRow("yyyy-mm-dd", true, DisplayName = "Date letters")]
    [DataRow("[h]:mm:ss", true, DisplayName = "An elapsed hour is kept")]
    [DataRow("General", false, DisplayName = "General")]
    [DataRow("\"day\" 0", false, DisplayName = "Quoted literals are stripped")]
    [DataRow("[Red]0.00", false, DisplayName = "A colour is stripped")]
    [DataRow("_d0\\y", false, DisplayName = "Letters after _ or \\ do not count")]
    [DataRow("0;d", false, DisplayName = "Only the first section counts")]
    [DataRow(null, false, DisplayName = "None")]
    public void IsDateFormat_Format_IsOpenpyxlsAnswer(string? format, bool expected)
    {
        Assert.AreEqual(expected, OpenpyxlNumberFormats.IsDateFormat(format));
    }

    [TestMethod]
    [DataRow("[h]:mm:ss", true, DisplayName = "Elapsed hours")]
    [DataRow("[MM]:SS.00", true, DisplayName = "Elapsed minutes in upper case")]
    [DataRow("h:mm", false, DisplayName = "A clock time")]
    [DataRow(null, false, DisplayName = "None")]
    public void IsTimeDeltaFormat_Format_IsOpenpyxlsAnswer(string? format, bool expected)
    {
        Assert.AreEqual(expected, OpenpyxlNumberFormats.IsTimeDeltaFormat(format));
    }
}
