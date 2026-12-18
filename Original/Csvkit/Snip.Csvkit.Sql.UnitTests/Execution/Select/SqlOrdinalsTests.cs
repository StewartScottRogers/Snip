using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>The ordinals of SQLite's <c>Nth ORDER BY term out of range</c> message (observed, sqlite3 3.50.4).</summary>
[TestClass]
public sealed class SqlOrdinalsTests
{
    [TestMethod]
    [DataRow(1, "1st")]
    [DataRow(2, "2nd")]
    [DataRow(3, "3rd")]
    [DataRow(4, "4th")]
    [DataRow(11, "11th")]
    [DataRow(12, "12th")]
    [DataRow(13, "13th")]
    [DataRow(21, "21st")]
    [DataRow(22, "22nd")]
    [DataRow(23, "23rd")]
    [DataRow(111, "111th")]
    public void Of_Number_IsEnglishOrdinal(int number, string expected)
    {
        string ordinal = SqlOrdinals.Of(number);

        Assert.AreEqual(expected, ordinal);
    }
}
