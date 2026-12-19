using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// The assignments after SET (sqlite.org <c>lang_update.html</c>, SQLite 3.50.4). Error rows are observed from the
/// pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlAssignmentListParserTests
{
    [TestMethod]
    public void Parse_SingleAndListAssignments_AreKept()
    {
        SqlUpdateStatement statement = (SqlUpdateStatement)ParseOne("UPDATE t SET \"a\" = 1, 'b' = 2, (c) = (3), (d, e) = (4, 5)");

        SqlAssignment[] assignments =
        [
            new(["a"], Integer("1")),
            new(["b"], Integer("2")),
            new(["c"], Integer("3")),
            new(["d", "e"], new SqlRowValueExpression([Integer("4"), Integer("5")])),
        ];
        Assert.AreEqual(new SqlList<SqlAssignment>(assignments), statement.Assignments);
    }

    /// <summary>Observed: a size mismatch (<c>2 columns assigned 1 values</c>) is not the parser's error.</summary>
    [TestMethod]
    public void Parse_ListAssignedOneValue_Parses()
    {
        SqlUpdateStatement statement = (SqlUpdateStatement)ParseOne("UPDATE t SET (a, b) = 1");

        Assert.AreEqual(new SqlAssignment(["a", "b"], Integer("1")), statement.Assignments.Single());
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("update t set;", "near \";\": syntax error")]
    [DataRow("update t set a;", "near \";\": syntax error")]
    [DataRow("update t set a =;", "near \";\": syntax error")]
    [DataRow("update t set a = 1,;", "near \";\": syntax error")]
    [DataRow("update t set t.a = 1", "near \".\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict do update set a;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict do update set (a, b);", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict do update set () = 1;", "near \")\": syntax error")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
