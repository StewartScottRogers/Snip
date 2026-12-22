using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// CREATE INDEX (sqlite.org <c>lang_createindex.html</c>, SQLite 3.50.4). Rows the page does not settle are observed
/// from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateIndexParserTests
{
    [TestMethod]
    public void Parse_PlainIndex_KeepsNameTableAndColumns()
    {
        SqlStatement statement = ParseOne("CREATE INDEX i ON t(a)");

        Assert.AreEqual(new SqlCreateIndexStatement(false, false, new SqlQualifiedName(null, "i"), "t", [new(Column("a"), SqlSortDirection.Ascending)], null) { Definition = "i ON t(a)" }, statement);
    }

    [TestMethod]
    public void Parse_EveryPart_IsKept()
    {
        SqlStatement statement = ParseOne("CREATE UNIQUE INDEX IF NOT EXISTS main.i ON 't'(a COLLATE nocase DESC, b + 1 ASC) WHERE a > 0");

        SqlIndexedColumn[] columns =
        [
            new(new SqlCollateExpression(Column("a"), "nocase"), SqlSortDirection.Descending),
            new(Binary(SqlBinaryOperator.Add, Column("b"), Integer("1")), SqlSortDirection.Ascending),
        ];
        SqlExpression where = Binary(SqlBinaryOperator.Greater, Column("a"), Integer("0"));
        Assert.AreEqual(new SqlCreateIndexStatement(true, true, new SqlQualifiedName("main", "i"), "t", [.. columns], where) { Definition = "i ON 't'(a COLLATE nocase DESC, b + 1 ASC) WHERE a > 0" }, statement);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("create index i on main.t(a)", "near \".\": syntax error")]
    [DataRow("create index i on t()", "near \")\": syntax error")]
    [DataRow("create index i on t;", "near \";\": syntax error")]
    [DataRow("create index i on t(a nulls first)", "unsupported use of NULLS FIRST")]
    [DataRow("create index i on t(a) where;", "near \";\": syntax error")]
    [DataRow("create index if exists i on t(a)", "near \"exists\": syntax error")]
    [DataRow("create index if on t(a)", "near \"on\": syntax error")]
    public void Parse_Malformed_IsSqlitesError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
