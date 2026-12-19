using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// Reading a text's numeric prefix: sqlite.org <c>lang_expr.html</c> section 13 (CAST) and <c>datatype3.html</c>
/// section 5 (arithmetic), SQLite 3.50.4 documentation. Rows marked observed come from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlNumericPrefixTests
{
    [TestMethod]
    [DataRow("", "integer:0")]
    [DataRow("   ", "integer:0")]
    [DataRow("+", "integer:0")]
    [DataRow(".", "integer:0")]
    [DataRow("-.", "integer:0")]
    [DataRow("-.5", "real:-0.5")]
    [DataRow("1 2", "integer:1")]
    [DataRow("1.5e3x", "real:1500.0")]
    [DataRow("1.5e-3", "real:0.0015")]
    [DataRow("2e", "integer:2")]
    [DataRow("2e-", "integer:2")]
    [DataRow("\t\n\f\r7", "integer:7")]
    public void ToNumber_Text_ReadsTheLongestNumber(string text, string expected)
    {
        string value = StoredValues.Describe(SqlNumericPrefix.Read(text).ToNumber());

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow(9.3e18, long.MaxValue)]
    [DataRow(9223372036854775807.0, long.MaxValue)]
    [DataRow(-9223372036854775808.0, long.MinValue)]
    [DataRow(-9.3e18, long.MinValue)]
    [DataRow(-2.5, -2L)]
    public void TruncateToInteger_Real_ClampsAndTruncates(double real, long expected)
    {
        long integer = SqlNumericPrefix.TruncateToInteger(real);

        Assert.AreEqual(expected, integer);
    }

    [TestMethod]
    [DataRow("-.5", 0L)]
    [DataRow("7.9", 7L)]
    public void ToInteger_Text_IsTheIntegerPartOnly(string text, long expected)
    {
        long integer = SqlNumericPrefix.Read(text).ToInteger();

        Assert.AreEqual(expected, integer);
    }
}
