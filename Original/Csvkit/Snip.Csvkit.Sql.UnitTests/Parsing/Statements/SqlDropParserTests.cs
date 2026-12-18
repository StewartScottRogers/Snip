using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// DROP TABLE, INDEX, VIEW and TRIGGER (sqlite.org <c>lang_droptable.html</c>, <c>lang_dropindex.html</c>,
/// <c>lang_dropview.html</c>, <c>lang_droptrigger.html</c>, SQLite 3.50.4). Error rows are observed from the pinned
/// sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlDropParserTests
{
    [TestMethod]
    [DataRow("DROP TABLE t", SqlDropObjectKind.Table, false)]
    [DataRow("drop index if exists t", SqlDropObjectKind.Index, true)]
    [DataRow("DROP VIEW IF EXISTS t", SqlDropObjectKind.View, true)]
    [DataRow("DROP TRIGGER 't'", SqlDropObjectKind.Trigger, false)]
    public void Parse_EachKind_KeepsKindAndIfExists(string sql, SqlDropObjectKind kind, bool ifExists)
    {
        SqlStatement statement = ParseOne(sql);

        Assert.AreEqual(new SqlDropStatement(kind, ifExists, TableT), statement);
    }

    [TestMethod]
    public void Parse_QualifiedName_KeepsTheSchema()
    {
        SqlStatement statement = ParseOne("DROP TABLE IF EXISTS main.if");

        Assert.AreEqual(new SqlDropStatement(SqlDropObjectKind.Table, true, new SqlQualifiedName("main", "if")), statement);
    }

    [TestMethod]
    [DataRow("drop table;", "near \";\": syntax error")]
    [DataRow("drop table if t", "near \"t\": syntax error")]
    [DataRow("drop table if;", "near \";\": syntax error")]
    [DataRow("drop foo t", "near \"foo\": syntax error")]
    [DataRow("drop \"table\" t", "near \"\"table\"\": syntax error")]
    [DataRow("drop table a.b.c", "near \".\": syntax error")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
