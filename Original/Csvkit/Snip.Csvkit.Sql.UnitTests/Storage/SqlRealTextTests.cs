using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>
/// A REAL converted to TEXT keeps 15 significant digits (<c>datatype3.html</c> section 3). The exact text is observed
/// from the sqlite3 3.50.4 shell: <c>SELECT CAST(x AS TEXT)</c>.
/// </summary>
[TestClass]
public sealed class SqlRealTextTests
{
    [TestMethod]
    [DataRow(1.0, "1.0")]
    [DataRow(-2.5, "-2.5")]
    [DataRow(0.1, "0.1")]
    [DataRow(0.30000000000000004, "0.3", DisplayName = "0.1*3 keeps 15 digits")]
    [DataRow(1.0 / 3, "0.333333333333333")]
    [DataRow(2.0 / 3, "0.666666666666667")]
    [DataRow(100.0, "100.0")]
    [DataRow(1e14, "100000000000000.0", DisplayName = "15 digits before the point are positional")]
    [DataRow(1e15, "1.0e+15", DisplayName = "16 digits before the point are exponent form")]
    [DataRow(1e300, "1.0e+300")]
    [DataRow(123456789012345678.0, "1.23456789012346e+17")]
    [DataRow(1e-4, "0.0001", DisplayName = "1e-4 is positional")]
    [DataRow(1.5e-4, "0.00015")]
    [DataRow(0.000123456, "0.000123456")]
    [DataRow(1e-5, "1.0e-05", DisplayName = "Below 1e-4 is exponent form, with two exponent digits")]
    [DataRow(-1e-300, "-1.0e-300")]
    [DataRow(4.9e-324, "4.94065645841247e-324")]
    [DataRow(1.7976931348623157e308, "1.79769313486232e+308")]
    [DataRow(9.999999999999999e14, "1.0e+15", DisplayName = "Rounding to 15 digits carries into the exponent")]
    [DataRow(0.0, "0.0")]
    [DataRow(-0.0, "0.0", DisplayName = "Negative zero is written 0.0")]
    [DataRow(double.PositiveInfinity, "Inf")]
    [DataRow(double.NegativeInfinity, "-Inf")]
    public void Format_AReal_WritesSqlitesText(double value, string expected)
    {
        string text = SqlRealText.Format(value);

        Assert.AreEqual(expected, text);
    }
}
