using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// Join clauses, from sqlite.org <c>syntax/join-clause.html</c>, <c>syntax/join-constraint.html</c> and
/// <c>lang_select.html</c> section 2.2 (SQLite 3.50.4): sources joined left to right, each join with ON or USING.
/// Rows marked observed were measured with the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlFromClauseParserTests
{
    [TestMethod]
    public void Parse_JoinOn_KeepsTheCondition()
    {
        SqlTableSource? source = FromOf("SELECT * FROM t JOIN u ON t.a = u.a");

        SqlExpression on = Binary(SqlBinaryOperator.Equal, new SqlColumnExpression(null, "t", "a", false), new SqlColumnExpression(null, "u", "a", false));
        Assert.AreEqual(Join(Table("t"), SqlJoinKind.Inner, Table("u"), on), source);
    }

    [TestMethod]
    public void Parse_JoinUsing_KeepsTheNames()
    {
        SqlTableSource? source = FromOf("SELECT * FROM t LEFT JOIN u USING (a, 'b', \"c\")");

        Assert.AreEqual(new SqlJoinSource(Table("t"), SqlJoinKind.Left, false, Table("u"), null, ["a", "b", "c"]), source);
    }

    [TestMethod]
    public void Parse_ThreeSources_NestToTheLeft()
    {
        SqlTableSource? source = FromOf("SELECT * FROM t, u CROSS JOIN v ON 1");

        SqlJoinSource left = Join(Table("t"), SqlJoinKind.Comma, Table("u"));
        Assert.AreEqual(Join(left, SqlJoinKind.Cross, Table("v"), Integer("1")), source);
    }

    [TestMethod]
    public void Parse_CommaJoinWithOn_Parses()
    {
        SqlTableSource? source = FromOf("SELECT * FROM t, u ON 1");

        Assert.AreEqual(Join(Table("t"), SqlJoinKind.Comma, Table("u"), Integer("1")), source, "observed: runs");
    }

    [TestMethod]
    public void Parse_NaturalJoinWithOn_ParsesForALaterStageToRefuse()
    {
        SqlTableSource? source = FromOf("SELECT * FROM t NATURAL JOIN u ON 1");

        Assert.AreEqual(new SqlJoinSource(Table("t"), SqlJoinKind.Inner, true, Table("u"), Integer("1"), []), source, "observed: refused only after a later syntax error");
    }

    [TestMethod]
    [DataRow("SELECT * FROM t ON 1", "a JOIN clause is required before ON", DisplayName = "ON after the first source (observed)")]
    [DataRow("SELECT * FROM t ON 1 WHERE", "a JOIN clause is required before ON", DisplayName = "ON, before a later syntax error (observed)")]
    [DataRow("SELECT * FROM t ON (", "incomplete input", DisplayName = "ON, after its own syntax error (observed)")]
    [DataRow("SELECT * FROM t USING (a)", "a JOIN clause is required before USING", DisplayName = "USING after the first source (observed)")]
    [DataRow("SELECT * FROM t USING (a) WHERE", "a JOIN clause is required before USING", DisplayName = "USING, before a later syntax error (observed)")]
    public void Parse_ConstraintWithoutJoin_IsSqlitesError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("SELECT * FROM t JOIN u ON 1 USING (a)", "near \"USING\": syntax error", DisplayName = "ON and USING (observed)")]
    [DataRow("SELECT * FROM t JOIN u ON 1 ON 2", "near \"ON\": syntax error", DisplayName = "Two ONs (observed)")]
    [DataRow("SELECT * FROM t JOIN u USING ()", "near \")\": syntax error", DisplayName = "Empty USING (observed)")]
    [DataRow("SELECT * FROM t JOIN u USING a", "near \"a\": syntax error", DisplayName = "USING without parentheses (observed)")]
    [DataRow("SELECT * FROM t JOIN u USING (a,)", "near \")\": syntax error", DisplayName = "Trailing comma in USING (observed)")]
    [DataRow("SELECT * FROM t JOIN", "incomplete input", DisplayName = "JOIN without a source (observed)")]
    [DataRow("SELECT * FROM t,", "incomplete input", DisplayName = "Comma without a source (observed)")]
    public void Parse_MalformedJoin_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
