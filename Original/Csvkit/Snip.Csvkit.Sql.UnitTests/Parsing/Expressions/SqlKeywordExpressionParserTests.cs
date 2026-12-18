using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// CASE (sqlite.org <c>lang_expr.html</c> section 7), CAST (section 13), EXISTS (section 10) and RAISE, SQLite 3.50.4.
/// Rows marked observed come from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlKeywordExpressionParserTests
{
    [TestMethod]
    public void Parse_CaseWithAnOperand_KeepsItAndEachBranch()
    {
        SqlExpression tree = Parse("CASE a WHEN 1 THEN 'one' WHEN 2 THEN 'two' ELSE 'many' END");

        SqlCaseExpression expected = new(Column("a"), [new SqlCaseBranch(Integer("1"), Text("one")), new SqlCaseBranch(Integer("2"), Text("two"))], Text("many"));
        Assert.AreEqual(expected, tree);
    }

    [TestMethod]
    public void Parse_CaseWithoutAnOperandOrElse_HasNeither()
    {
        SqlExpression tree = Parse("CASE WHEN a > 1 THEN b END");

        Assert.AreEqual(new SqlCaseExpression(null, [new SqlCaseBranch(Binary(SqlBinaryOperator.Greater, Column("a"), Integer("1")), Column("b"))], null), tree);
    }

    /// <summary>Observed: <c>SELECT CASE END</c> is <c>incomplete input</c>, END being read as the operand, a column.</summary>
    [TestMethod]
    [DataRow("CASE END", "incomplete input")]
    [DataRow("CASE 1 ELSE 2 END", "near \"ELSE\": syntax error")]
    [DataRow("CASE WHEN 1 THEN 2;", "near \";\": syntax error")]
    [DataRow("CASE WHEN 1 THEN 2 ELSE 3;", "near \";\": syntax error")]
    [DataRow("CASE WHEN 1 2 END", "near \"2\": syntax error")]
    public void Parse_MalformedCase_IsSQLitesError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("CAST(a AS INTEGER)", "INTEGER")]
    [DataRow("CAST(a AS unsigned  big int)", "unsigned  big int")]
    [DataRow("CAST(a AS VARCHAR (10))", "VARCHAR (10)")]
    [DataRow("CAST(a AS DECIMAL(10, -2))", "DECIMAL(10, -2)")]
    [DataRow("CAST(a AS FLOAT(+1.5))", "FLOAT(+1.5)")]
    [DataRow("CAST(a AS 'integer')", "'integer'")]
    [DataRow("CAST(a AS key)", "key")]
    [DataRow("CAST(a AS)", "")]
    public void Parse_Cast_KeepsTheTypeNameAsWritten(string sql, string typeName)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(new SqlCastExpression(Column("a"), typeName), tree);
    }

    /// <summary>Observed: <c>CAST(1 AS VARCHAR(10, 20, 30))</c>, <c>CAST(1 AS VARCHAR(x))</c>, <c>SELECT CAST(1)</c>.</summary>
    [TestMethod]
    [DataRow("CAST(a AS VARCHAR(10, 20, 30))", "near \",\": syntax error")]
    [DataRow("CAST(a AS VARCHAR(x))", "near \"x\": syntax error")]
    [DataRow("CAST(a)", "near \")\": syntax error")]
    [DataRow("CAST a", "near \"a\": syntax error")]
    [DataRow("CAST(a AS (10))", "near \"(\": syntax error")]
    [DataRow("CAST(a AS INT", "incomplete input")]
    public void Parse_MalformedCast_IsSQLitesError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    public void Parse_Exists_IsGivenToTheSelectParser()
    {
        SqlExpression tree = Parse("EXISTS (SELECT 1)");

        Assert.AreEqual(new SqlExistsExpression(ExpressionTrees.Select(Integer("1"), "1")), tree);
    }

    [TestMethod]
    public void Parse_NotExists_NegatesTheExists()
    {
        SqlExpression tree = Parse("NOT EXISTS (SELECT 1)");

        Assert.AreEqual(Unary(SqlUnaryOperator.Not, new SqlExistsExpression(ExpressionTrees.Select(Integer("1"), "1"))), tree);
    }

    /// <summary>Observed: <c>SELECT EXISTS 1</c> and <c>SELECT EXISTS (1)</c>.</summary>
    [TestMethod]
    [DataRow("EXISTS 1", "near \"1\": syntax error")]
    [DataRow("EXISTS (1)", "near \"1\": syntax error")]
    [DataRow("EXISTS (SELECT 1", "incomplete input")]
    public void Parse_MalformedExists_IsSQLitesError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    /// <summary>Observed: <c>SELECT RAISE(IGNORE)</c> and <c>SELECT RAISE(ABORT, 'x')</c>.</summary>
    [TestMethod]
    [DataRow("RAISE(IGNORE)")]
    [DataRow("RAISE(ROLLBACK, 'x')")]
    [DataRow("RAISE(ABORT, 'x')")]
    [DataRow("RAISE(FAIL, 'x' || 'y')")]
    public void Parse_Raise_IsRefusedOutsideATrigger(string sql)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual("RAISE() may only be used within a trigger-program", error);
    }

    /// <summary>Observed: <c>SELECT RAISE FROM ...</c> and <c>SELECT RAISE(1)</c>.</summary>
    [TestMethod]
    [DataRow("RAISE", "incomplete input")]
    [DataRow("RAISE(1)", "near \"1\": syntax error")]
    [DataRow("RAISE(ABORT)", "near \")\": syntax error")]
    [DataRow("RAISE(IGNORE, 'x')", "near \",\": syntax error")]
    public void Parse_MalformedRaise_IsSQLitesSyntaxError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
