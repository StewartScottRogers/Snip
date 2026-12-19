using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// Operands (sqlite.org <c>lang_expr.html</c> sections 1 to 4, 9 and 11, SQLite 3.50.4): literals, parameters, column
/// names, parentheses, row values (<c>rowvalue.html</c>) and scalar subqueries. Rows marked observed come from the pinned
/// sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlPrimaryParserTests
{
    [TestMethod]
    [DataRow("42", SqlLiteralKind.Integer, "42")]
    [DataRow("1_000", SqlLiteralKind.Integer, "1000")]
    [DataRow("1.5e3", SqlLiteralKind.Real, "1.5e3")]
    [DataRow("0x1F", SqlLiteralKind.HexInteger, "0x1F")]
    [DataRow("'it''s'", SqlLiteralKind.String, "it's")]
    [DataRow("x'0A1b'", SqlLiteralKind.Blob, "0A1b")]
    [DataRow("null", SqlLiteralKind.Null, "NULL")]
    [DataRow("CURRENT_TIME", SqlLiteralKind.CurrentTime, "CURRENT_TIME")]
    [DataRow("current_date", SqlLiteralKind.CurrentDate, "CURRENT_DATE")]
    [DataRow("CURRENT_TIMESTAMP", SqlLiteralKind.CurrentTimestamp, "CURRENT_TIMESTAMP")]
    public void Parse_Literal_KeepsItsKindAndValue(string sql, SqlLiteralKind kind, string value)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(new SqlLiteralExpression(kind, value), tree);
    }

    [TestMethod]
    [DataRow("?")]
    [DataRow("?1")]
    [DataRow("?32766")]
    [DataRow(":name")]
    [DataRow("@name")]
    [DataRow("$name")]
    public void Parse_Parameter_KeepsItsText(string sql)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(new SqlParameterExpression(sql), tree);
    }

    /// <summary>Observed: <c>SELECT ?0</c>, <c>SELECT ?32767</c> and <c>SELECT ?99999999999999999999</c>.</summary>
    [TestMethod]
    [DataRow("?0")]
    [DataRow("?32767")]
    [DataRow("?99999999999999999999")]
    public void Parse_NumberedParameterOutOfRange_IsSQLitesError(string sql)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual("variable number must be between ?1 and ?32766", error);
    }

    /// <summary>Observed: <c>SELECT ?0 @</c> reports the unrecognized token, read before the parameter is checked.</summary>
    [TestMethod]
    public void Parse_UnrecognizedTokenAfterAnOutOfRangeParameter_IsReportedFirst()
    {
        string error = ErrorOf("?0 @");

        Assert.AreEqual("unrecognized token: \"@\"", error);
    }

    [TestMethod]
    [DataRow("a", "a", false)]
    [DataRow("\"a b\"", "a b", true)]
    [DataRow("[a b]", "a b", false)]
    [DataRow("`a`", "a", false)]
    public void Parse_ColumnName_KeepsHowItWasQuoted(string sql, string name, bool isDoubleQuoted)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(new SqlColumnExpression(null, null, name, isDoubleQuoted), tree);
    }

    [TestMethod]
    public void Parse_TableAndColumn_KeepsBoth()
    {
        SqlExpression tree = Parse("t.\"a\"");

        Assert.AreEqual(new SqlColumnExpression(null, "t", "a", false), tree);
    }

    [TestMethod]
    public void Parse_SchemaTableAndColumn_KeepsAllThree()
    {
        SqlExpression tree = Parse("main.t.a");

        Assert.AreEqual(new SqlColumnExpression("main", "t", "a", false), tree);
    }

    /// <summary>Observed: <c>SELECT key FROM (SELECT 1 AS "key")</c> is 1 (sqlite.org <c>quirks.html</c> section 9).</summary>
    [TestMethod]
    [DataRow("key")]
    [DataRow("Replace")]
    [DataRow("like")]
    [DataRow("end")]
    [DataRow("left")]
    public void Parse_KeywordThatCanBeAName_IsAColumnInItsWrittenCase(string sql)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(Column(sql), tree);
    }

    /// <summary>Observed: <c>SELECT t.cast FROM (SELECT 1 AS "cast") t</c> is 1.</summary>
    [TestMethod]
    public void Parse_KeywordWithAMeaningOfItsOwnAfterADot_IsAColumn()
    {
        SqlExpression tree = Parse("t.cast");

        Assert.AreEqual(new SqlColumnExpression(null, "t", "cast", false), tree);
    }

    [TestMethod]
    public void Parse_RowValue_KeepsEachValue()
    {
        SqlExpression tree = Parse("(1, a)");

        Assert.AreEqual(new SqlRowValueExpression([Integer("1"), Column("a")]), tree);
    }

    [TestMethod]
    public void Parse_OneValueInParentheses_IsThatValue()
    {
        SqlExpression tree = Parse("((a))");

        Assert.AreEqual(Column("a"), tree);
    }

    [TestMethod]
    public void Parse_ScalarSubquery_IsGivenToTheSelectParser()
    {
        SqlExpression tree = Parse("(SELECT a + 1) * 2");

        SqlSubqueryExpression subquery = new(ExpressionTrees.Select(Binary(SqlBinaryOperator.Add, Column("a"), Integer("1")), "a + 1"));
        Assert.AreEqual(Binary(SqlBinaryOperator.Multiply, subquery, Integer("2")), tree);
    }

    /// <summary>Observed: <c>SELECT t.;</c>, <c>SELECT -;</c>, <c>SELECT 1 + +;</c>.</summary>
    [TestMethod]
    [DataRow("t.;", "near \";\": syntax error")]
    [DataRow("-;", "near \";\": syntax error")]
    [DataRow("1 + +;", "near \";\": syntax error")]
    [DataRow("t. 1", "near \"1\": syntax error")]
    [DataRow("SELECT", "near \"SELECT\": syntax error")]
    [DataRow("*", "near \"*\": syntax error")]
    [DataRow("(SELECT 1", "incomplete input")]
    [DataRow("(1, 2", "incomplete input")]
    public void Parse_MalformedOperand_IsSQLitesError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
