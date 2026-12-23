using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Xls;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary><see cref="XlsDates"/>: xlrd 2.0.2's <c>xldate_as_datetime</c>, measured through in2csv.</summary>
[TestClass]
public sealed class XlsDatesTests
{
    [TestMethod]
    [DataRow(1, "1900-01-01T00:00:00.000")]
    [DataRow(59, "1900-02-28T00:00:00.000")]
    [DataRow(60, "1900-02-28T00:00:00.000")]
    [DataRow(61, "1900-03-01T00:00:00.000")]
    [DataRow(0.5, "1899-12-31T12:00:00.000")]
    [DataRow(-1.5, "1899-12-29T12:00:00.000")]
    [DataRow(45000.999999999, "2023-03-16T00:00:00.000")]
    [DataRow(45000.0000001, "2023-03-15T00:00:00.009")]
    [DataRow(2958465.5, "9999-12-31T12:00:00.000")]
    public void ToDateTime_From1900_CountsTheDayThatNeverWas(double days, string expected) =>
        Assert.AreEqual(expected, XlsDates.ToDateTime(days, from1904: false).ToString("yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture));

    [TestMethod]
    public void ToDateTime_From1904_CountsFromJanuaryTheFirst() =>
        Assert.AreEqual(new DateTime(1904, 4, 10, 6, 0, 0, DateTimeKind.Unspecified), XlsDates.ToDateTime(100.25, from1904: true));

    [TestMethod]
    [DataRow(double.NaN, "ValueError", "cannot convert float NaN to integer")]
    [DataRow(double.NegativeInfinity, "OverflowError", "cannot convert float infinity to integer")]
    [DataRow(1e300, "OverflowError", "Python int too large to convert to C int")]
    [DataRow(-1e300, "OverflowError", "Python int too large to convert to C int")]
    [DataRow(1e9, "OverflowError", "days=1000000000; must have magnitude <= 999999999")]
    [DataRow(-1e9, "OverflowError", "days=-1000000000; must have magnitude <= 999999999")]
    [DataRow(2958466, "OverflowError", "date value out of range")]
    [DataRow(-800000, "OverflowError", "date value out of range")]
    public void ToDateTime_OutsidePythonsRange_RaisesWhatPythonDoes(double days, string typeName, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => XlsDates.ToDateTime(days, from1904: false));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }
}
