using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>The layout of a CREATE TABLE text SQLite composes itself, observed from <c>CREATE TABLE ... AS SELECT</c> in the sqlite3 3.50.4 shell.</summary>
[TestClass]
public sealed class SqlCreateTableTextTests
{
    [TestMethod]
    [DataRow("t", 39, "")]
    [DataRow("tttttttttt", 30, "")]
    [DataRow("t t", 37, "")]
    [DataRow("t\"t", 36, "", DisplayName = "A quote in the table's name counts twice")]
    [DataRow("t", 38, "-")]
    [DataRow("t", 37, "\"", DisplayName = "A quote in a column's name counts twice")]
    [DataRow("t", 37, "é", DisplayName = "Bytes count, not characters")]
    public void Of_OneColumn_IsOnOneLineUpToTheObservedLength(string table, int letters, string ending)
    {
        string longest = SqlCreateTableText.Of(table, [Column(new string('a', letters) + ending, "INT")]);
        string longer = SqlCreateTableText.Of(table, [Column(new string('a', letters + 1) + ending, "INT")]);

        Assert.DoesNotContain("\n", longest);
        Assert.EndsWith(" INT)", longest);
        Assert.Contains("(\n  ", longer);
        Assert.EndsWith(" INT\n)", longer);
    }

    [TestMethod]
    public void Of_TwoColumns_CountEachColumn()
    {
        string longest = SqlCreateTableText.Of("t", [Column(new string('a', 31), string.Empty), Column("b", string.Empty)]);
        string longer = SqlCreateTableText.Of("t", [Column(new string('a', 32), string.Empty), Column("b", string.Empty)]);

        Assert.AreEqual($"CREATE TABLE t({new string('a', 31)},b)", longest);
        Assert.AreEqual($"CREATE TABLE t(\n  {new string('a', 32)},\n  b\n)", longer);
    }

    private static SqlColumnDefinition Column(string name, string type) => new(name, type, []);
}
