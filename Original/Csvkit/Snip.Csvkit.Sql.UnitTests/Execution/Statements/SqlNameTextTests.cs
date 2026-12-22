using Snip.Csvkit.Sql.Execution.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>Names in a CREATE TABLE text SQLite composes itself, observed from <c>CREATE TABLE ... AS SELECT</c> in the sqlite3 3.50.4 shell.</summary>
[TestClass]
public sealed class SqlNameTextTests
{
    [TestMethod]
    [DataRow("a", "a")]
    [DataRow("X_9", "X_9")]
    [DataRow("_", "_")]
    [DataRow("rowid", "rowid")]
    [DataRow("c d", "\"c d\"")]
    [DataRow("a$b", "\"a$b\"")]
    [DataRow("1x", "\"1x\"")]
    [DataRow("", "\"\"")]
    [DataRow("é", "\"é\"")]
    [DataRow("q\"q", "\"q\"\"q\"")]
    [DataRow("select", "\"select\"")]
    [DataRow("key", "\"key\"", DisplayName = "A keyword SQLite takes as a name is quoted too")]
    public void Of_Name_IsQuotedWhenSqliteQuotesIt(string name, string expected)
    {
        string text = SqlNameText.Of(name);

        Assert.AreEqual(expected, text);
    }
}
