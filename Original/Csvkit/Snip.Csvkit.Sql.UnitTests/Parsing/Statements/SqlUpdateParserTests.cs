using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// UPDATE (sqlite.org <c>lang_update.html</c>, SQLite 3.50.4); its FROM clause goes to the SELECT parser. Error rows
/// are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlUpdateParserTests
{
    private static readonly SqlAssignment AIsOne = new(["a"], Integer("1"));

    [TestMethod]
    public void Parse_Plain_KeepsTableAndAssignments()
    {
        SqlStatement statement = ParseOne("UPDATE t SET a = 1");

        Assert.AreEqual(new SqlUpdateStatement([], null, TableT, null, [AIsOne], null, null, []), statement);
    }

    [TestMethod]
    public void Parse_EveryPart_IsKept()
    {
        SqlStatement statement = ParseOne("UPDATE OR IGNORE main.t AS x SET a = 1 FROM u WHERE b RETURNING *");

        SqlTableReference from = new(new SqlQualifiedName(null, "u"), null);
        SqlUpdateStatement expected = new([], SqlConflictResolution.Ignore, new SqlQualifiedName("main", "t"), "x", [AIsOne], from, Column("b"), [new SqlStarResultColumn(null)]);
        Assert.AreEqual(expected, statement);
    }

    [TestMethod]
    [DataRow("UPDATE t INDEXED BY i SET a = 1")]
    [DataRow("UPDATE t NOT INDEXED SET a = 1")]
    public void Parse_IndexHint_ParsesAndIsNotKept(string sql)
    {
        SqlStatement statement = ParseOne(sql);

        Assert.AreEqual(new SqlUpdateStatement([], null, TableT, null, [AIsOne], null, null, []), statement);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("update t set a = 1 order by a limit 1", "near \"order\": syntax error")]
    [DataRow("update t x set a = 1", "near \"x\": syntax error")]
    [DataRow("update t set a = 1 from;", "near \";\": syntax error")]
    [DataRow("update set a = 1", "near \"set\": syntax error")]
    [DataRow("update or foo t set a = 1", "near \"foo\": syntax error")]
    [DataRow("update t indexed i set a = 1", "near \"i\": syntax error")]
    [DataRow("update t not set a = 1", "near \"set\": syntax error")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
