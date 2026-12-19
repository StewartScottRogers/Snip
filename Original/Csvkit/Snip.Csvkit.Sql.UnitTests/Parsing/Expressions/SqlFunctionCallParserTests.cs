using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Parsing.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// Function calls (sqlite.org <c>lang_expr.html</c> section 15 and <c>lang_aggfunc.html</c>, SQLite 3.50.4):
/// <c>name(*)</c>, <c>name([DISTINCT|ALL] arguments [ORDER BY ...])</c>, then <c>FILTER (WHERE ...)</c>. Rows marked
/// observed come from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlFunctionCallParserTests
{
    [TestMethod]
    public void Parse_Arguments_AreKeptInOrder()
    {
        SqlExpression tree = Parse("substr(a, 1, 2)");

        Assert.AreEqual(Call("substr", Column("a"), Integer("1"), Integer("2")), tree);
    }

    [TestMethod]
    public void Parse_NoArguments_HasAnEmptyList()
    {
        SqlExpression tree = Parse("random()");

        Assert.AreEqual(Call("random"), tree);
    }

    [TestMethod]
    public void Parse_Star_IsMarked()
    {
        SqlExpression tree = Parse("count(*)");

        Assert.AreEqual(new SqlFunctionCallExpression("count", false, true, [], [], null), tree);
    }

    [TestMethod]
    public void Parse_Distinct_IsMarked()
    {
        SqlExpression tree = Parse("count(DISTINCT a)");

        Assert.AreEqual(new SqlFunctionCallExpression("count", true, false, [Column("a")], [], null), tree);
    }

    /// <summary>Observed: <c>SELECT abs(ALL -1)</c> is 1, and <c>SELECT f(DISTINCT)</c> parses (then has no such function).</summary>
    [TestMethod]
    [DataRow("abs(ALL a)", false, 1)]
    [DataRow("f(DISTINCT)", true, 0)]
    public void Parse_AllOrDistinctWithFewArguments_IsAccepted(string sql, bool isDistinct, int argumentCount)
    {
        SqlFunctionCallExpression call = (SqlFunctionCallExpression)Parse(sql);

        Assert.AreEqual(isDistinct, call.IsDistinct);
        Assert.HasCount(argumentCount, call.Arguments);
    }

    /// <summary>Observed: <c>group_concat(x, ',' ORDER BY x DESC)</c> gives <c>2,1</c> for the rows 1 and 2.</summary>
    [TestMethod]
    public void Parse_OrderByInsideTheParentheses_KeepsTheTerms()
    {
        SqlExpression tree = Parse("group_concat(x, ',' ORDER BY x DESC, y)");

        SqlOrderingTerm[] terms = [new(Column("x"), SqlSortDirection.Descending, SqlNullsOrder.Default), new(Column("y"), SqlSortDirection.Ascending, SqlNullsOrder.Default)];
        Assert.AreEqual(new SqlFunctionCallExpression("group_concat", false, false, [Column("x"), Text(",")], [.. terms], null), tree);
    }

    [TestMethod]
    public void Parse_Filter_KeepsTheCondition()
    {
        SqlExpression tree = Parse("count(*) FILTER (WHERE a > 1)");

        Assert.AreEqual(new SqlFunctionCallExpression("count", false, true, [], [], Binary(SqlBinaryOperator.Greater, Column("a"), Integer("1"))), tree);
    }

    [TestMethod]
    public void Parse_FilterAfterArguments_KeepsTheCondition()
    {
        SqlExpression tree = Parse("sum(a) filter (where b)");

        Assert.AreEqual(new SqlFunctionCallExpression("sum", false, false, [Column("a")], [], Column("b")), tree);
    }

    /// <summary>Observed: <c>SELECT count(*) FILTER WHERE 1</c> is 1, FILTER being the column's alias.</summary>
    [TestMethod]
    public void ParseExpression_FilterWithoutAParenthesis_IsLeftAtTheCursor()
    {
        SqlExpressionParser parser = ParserOver("count(*) FILTER WHERE 1");

        SqlExpression tree = parser.ParseExpression();

        Assert.AreEqual(new SqlFunctionCallExpression("count", false, true, [], [], null), tree);
        Assert.IsTrue(parser.Cursor.IsKeyword("FILTER"));
    }

    [TestMethod]
    public void ParseExpression_Over_IsLeftAtTheCursor()
    {
        SqlExpressionParser parser = ParserOver("count(*) OVER ()");

        parser.ParseExpression();

        Assert.IsTrue(parser.Cursor.IsKeyword("OVER"));
    }

    /// <summary>Observed: <c>SELECT replace(1)</c> and <c>SELECT left(1)</c> are calls, failing only on arity or existence.</summary>
    [TestMethod]
    [DataRow("replace(a)", "replace")]
    [DataRow("LEFT(a)", "LEFT")]
    [DataRow("\"abs\"(a)", "abs")]
    public void Parse_KeywordOrQuotedName_IsAFunctionName(string sql, string name)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(Call(name, Column("a")), tree);
    }

    /// <summary>Observed: <c>SELECT abs(1,)</c>, <c>SELECT f(DISTINCT *)</c>, <c>SELECT abs(;</c>.</summary>
    [TestMethod]
    [DataRow("abs(1,)", "near \")\": syntax error")]
    [DataRow("f(DISTINCT *)", "near \"*\": syntax error")]
    [DataRow("abs(;", "near \";\": syntax error")]
    [DataRow("count(* 1)", "near \"1\": syntax error")]
    [DataRow("f(a ORDER x)", "near \"x\": syntax error")]
    [DataRow("count(*) FILTER (a)", "near \"a\": syntax error")]
    [DataRow("count(*) FILTER (WHERE a", "incomplete input")]
    public void Parse_MalformedCall_IsSQLitesError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
