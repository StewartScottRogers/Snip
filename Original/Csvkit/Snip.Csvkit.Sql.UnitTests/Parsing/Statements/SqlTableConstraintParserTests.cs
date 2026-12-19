using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// Table constraints (sqlite.org <c>syntax/table-constraint.html</c>, SQLite 3.50.4). Rows the page does not settle
/// are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlTableConstraintParserTests
{
    private static SqlTableConstraint ConstraintOf(string constraint) =>
        ParseCreateTable($"CREATE TABLE t(a, b, {constraint})").Constraints.Single();

    [TestMethod]
    public void Parse_PrimaryKey_KeepsColumnsAndConflict()
    {
        SqlTableConstraint constraint = ConstraintOf("PRIMARY KEY (a, b DESC) ON CONFLICT IGNORE");

        Assert.AreEqual(new SqlPrimaryKeyTableConstraint(null, [new(Column("a"), SqlSortDirection.Ascending), new(Column("b"), SqlSortDirection.Descending)], SqlConflictResolution.Ignore), constraint);
    }

    /// <summary>Observed: <c>PRIMARY KEY (a AUTOINCREMENT)</c> parses (SQLite then wants an INTEGER column).</summary>
    [TestMethod]
    public void Parse_PrimaryKeyWithAutoincrement_ParsesAndIsNotKept()
    {
        SqlTableConstraint constraint = ConstraintOf("PRIMARY KEY (a AUTOINCREMENT)");

        Assert.AreEqual(new SqlPrimaryKeyTableConstraint(null, [new(Column("a"), SqlSortDirection.Ascending)], null), constraint);
    }

    [TestMethod]
    public void Parse_Unique_KeepsColumnsAndConflict()
    {
        SqlTableConstraint constraint = ConstraintOf("UNIQUE (a COLLATE nocase) ON CONFLICT REPLACE");

        Assert.AreEqual(new SqlUniqueTableConstraint(null, [new(new SqlCollateExpression(Column("a"), "nocase"), SqlSortDirection.Ascending)], SqlConflictResolution.Replace), constraint);
    }

    /// <summary>Observed: a table's <c>CHECK (a) ON CONFLICT IGNORE</c> parses.</summary>
    [TestMethod]
    public void Parse_CheckWithConflict_KeepsTheCondition()
    {
        SqlTableConstraint constraint = ConstraintOf("CHECK (a) ON CONFLICT IGNORE");

        Assert.AreEqual(new SqlCheckTableConstraint(null, Column("a"), "a"), constraint);
    }

    /// <summary>
    /// Observed: SQLite names an unnamed CHECK by its condition from the first token to the last, inner spacing kept:
    /// <c>CHECK ( c  &lt;  10 )</c> fails as <c>CHECK constraint failed: c  &lt;  10</c>.
    /// </summary>
    [TestMethod]
    public void Parse_Check_KeepsTheConditionAsWritten()
    {
        SqlTableConstraint constraint = ConstraintOf("CHECK ( c  <  10 )");

        Assert.AreEqual("c  <  10", ((SqlCheckTableConstraint)constraint).Text);
    }

    [TestMethod]
    [DataRow("FOREIGN KEY (a) REFERENCES u")]
    [DataRow("FOREIGN KEY (a) REFERENCES u DEFERRABLE INITIALLY DEFERRED")]
    [DataRow("FOREIGN KEY (a) REFERENCES u NOT DEFERRABLE")]
    public void Parse_ForeignKey_KeepsChildColumnsAndParent(string sql)
    {
        SqlTableConstraint constraint = ConstraintOf(sql);

        Assert.AreEqual(new SqlForeignKeyTableConstraint(null, ["a"], new SqlForeignKeyReference("u", [])), constraint);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE z(a, primary key (a nulls last))", "unsupported use of NULLS LAST")]
    [DataRow("CREATE TABLE z(a, unique (a desc nulls first))", "unsupported use of NULLS FIRST")]
    [DataRow("CREATE TABLE z(a, unique (a) on conflict ignore, primary key (a, b) on conflict foo)", "near \"foo\": syntax error")]
    [DataRow("CREATE TABLE z(a, primary key ())", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a, check ())", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a, foreign key a references u)", "near \"a\": syntax error")]
    [DataRow("CREATE TABLE z(a, foreign key () references u)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a, foreign key (a, ) references u)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a, foreign key (a) u)", "near \"u\": syntax error")]
    [DataRow("CREATE TABLE z(a, foreign key (a) references)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(x, foreign key (x) references u deferrable deferrable)", "near \"deferrable\": syntax error")]
    [DataRow("CREATE TABLE z(x, foreign key (x) references u not null)", "near \"null\": syntax error")]
    [DataRow("CREATE TABLE z(x, foreign key (x desc) references u)", "syntax error after column name \"x\"")]
    public void Parse_Malformed_IsSqlitesError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
