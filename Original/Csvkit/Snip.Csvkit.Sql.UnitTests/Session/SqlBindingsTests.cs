using Snip.Csvkit.Sql.Session;

namespace Snip.Csvkit.Sql.UnitTests.Session;

/// <summary>Parameter numbers: sqlite.org <c>lang_expr.html</c> section 4, SQLite 3.50.4 documentation.</summary>
[TestClass]
public sealed class SqlBindingsTests
{
    [TestMethod]
    [DataRow("SELECT 1", 0)]
    [DataRow("SELECT '?', \":a\" /* ? */ -- :b", 0, DisplayName = "Quoted text and comments hold no parameter")]
    [DataRow("SELECT ?, ?", 2)]
    [DataRow("SELECT ?5", 5, DisplayName = "?NNN is number NNN")]
    [DataRow("SELECT ?5, ?", 6, DisplayName = "? is one more than the largest so far")]
    [DataRow("SELECT ?, ?, ?1", 2)]
    [DataRow("SELECT :a, @a, $a, :a", 3, DisplayName = "A name seen before keeps its number")]
    public void CountNeeded_Statement_IsItsLargestParameterNumber(string sql, int expected)
    {
        int needed = SqlBindings.CountNeeded(sql);

        Assert.AreEqual(expected, needed);
    }
}
