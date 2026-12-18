using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// The equality level of sqlite.org <c>lang_expr.html</c> section 2 (SQLite 3.50.4): <c>= == &lt;&gt; != IS</c>,
/// <c>IS NOT</c>, <c>IS [NOT] DISTINCT FROM</c>, <c>BETWEEN</c>, <c>IN</c>, <c>MATCH LIKE REGEXP GLOB</c> (each with an
/// optional NOT), <c>ISNULL NOTNULL NOT NULL</c>, all of one precedence. Section 2: "The IS NOT DISTINCT FROM operator
/// is an alternative spelling for the IS operator. Likewise, the IS DISTINCT FROM operator means the same thing as
/// IS NOT." Error rows are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlEqualityLevelParserTests
{
    [TestMethod]
    [DataRow("a IS b", SqlBinaryOperator.Is)]
    [DataRow("a IS NOT b", SqlBinaryOperator.IsNot)]
    [DataRow("a IS DISTINCT FROM b", SqlBinaryOperator.IsNot)]
    [DataRow("a IS NOT DISTINCT FROM b", SqlBinaryOperator.Is)]
    [DataRow("a == b", SqlBinaryOperator.Equal)]
    [DataRow("a != b", SqlBinaryOperator.NotEqual)]
    public void Parse_IsAndEqualitySpellings_GiveTheirOperator(string sql, SqlBinaryOperator expected)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(Binary(expected, Column("a"), Column("b")), tree);
    }

    [TestMethod]
    [DataRow("a ISNULL", SqlBinaryOperator.Is)]
    [DataRow("a IS NULL", SqlBinaryOperator.Is)]
    [DataRow("a NOTNULL", SqlBinaryOperator.IsNot)]
    [DataRow("a NOT NULL", SqlBinaryOperator.IsNot)]
    [DataRow("a IS NOT NULL", SqlBinaryOperator.IsNot)]
    public void Parse_NullTests_CompareWithNull(string sql, SqlBinaryOperator expected)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(Binary(expected, Column("a"), Null()), tree);
    }

    [TestMethod]
    public void Parse_PostfixNullTestThenEquality_AssociatesToTheLeft()
    {
        SqlExpression tree = Parse("a ISNULL = 0");

        Assert.AreEqual(Binary(SqlBinaryOperator.Equal, Binary(SqlBinaryOperator.Is, Column("a"), Null()), Integer("0")), tree);
    }

    [TestMethod]
    [DataRow("x BETWEEN 1 AND 2", false)]
    [DataRow("x NOT BETWEEN 1 AND 2", true)]
    public void Parse_Between_GivesBothBounds(string sql, bool isNegated)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(new SqlBetweenExpression(Column("x"), isNegated, Integer("1"), Integer("2")), tree);
    }

    /// <summary>Observed: <c>SELECT 1 BETWEEN 0 AND 2 AND 0</c> is 0, the BETWEEN taking the first AND.</summary>
    [TestMethod]
    public void Parse_BetweenThenAnd_TakesTheFirstAndAsItsOwn()
    {
        SqlExpression tree = Parse("x BETWEEN 1 AND 2 AND y");

        Assert.AreEqual(Binary(SqlBinaryOperator.And, new SqlBetweenExpression(Column("x"), false, Integer("1"), Integer("2")), Column("y")), tree);
    }

    [TestMethod]
    public void Parse_BetweenBoundsWithOperators_TakeTheHigherLevels()
    {
        SqlExpression tree = Parse("x BETWEEN a = b AND c + 1 = d");

        SqlBetweenExpression between = new(Column("x"), false, Binary(SqlBinaryOperator.Equal, Column("a"), Column("b")), Binary(SqlBinaryOperator.Add, Column("c"), Integer("1")));
        Assert.AreEqual(Binary(SqlBinaryOperator.Equal, between, Column("d")), tree);
    }

    [TestMethod]
    [DataRow("a LIKE b", SqlPatternOperator.Like, false)]
    [DataRow("a NOT LIKE b", SqlPatternOperator.Like, true)]
    [DataRow("a GLOB b", SqlPatternOperator.Glob, false)]
    [DataRow("a NOT GLOB b", SqlPatternOperator.Glob, true)]
    [DataRow("a REGEXP b", SqlPatternOperator.Regexp, false)]
    [DataRow("a NOT REGEXP b", SqlPatternOperator.Regexp, true)]
    [DataRow("a MATCH b", SqlPatternOperator.Match, false)]
    [DataRow("a NOT MATCH b", SqlPatternOperator.Match, true)]
    public void Parse_PatternOperators_GiveTheirOperator(string sql, SqlPatternOperator pattern, bool isNegated)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(new SqlPatternExpression(pattern, isNegated, Column("a"), Column("b"), null), tree);
    }

    [TestMethod]
    public void Parse_LikeWithEscape_KeepsTheEscape()
    {
        SqlExpression tree = Parse("a LIKE '%!%%' ESCAPE '!'");

        Assert.AreEqual(new SqlPatternExpression(SqlPatternOperator.Like, false, Column("a"), Text("%!%%"), Text("!")), tree);
    }

    /// <summary>
    /// Observed: <c>SELECT 'a' LIKE 'a' ESCAPE 'x' || 'y'</c> fails with <c>ESCAPE expression must be a single
    /// character</c> and <c>SELECT 'a' LIKE 'a' ESCAPE 'xy' &lt; 'z'</c> is 1, so the ESCAPE takes the comparison level;
    /// <c>SELECT 'a' LIKE 'a' ESCAPE 'x' = 0</c> is 0, so an equality ends it.
    /// </summary>
    [TestMethod]
    public void Parse_EscapeExpression_TakesTheComparisonLevelAndStopsAtEquality()
    {
        SqlExpression tree = Parse("a LIKE b ESCAPE c < d = e");

        SqlPatternExpression like = new(SqlPatternOperator.Like, false, Column("a"), Column("b"), Binary(SqlBinaryOperator.Less, Column("c"), Column("d")));
        Assert.AreEqual(Binary(SqlBinaryOperator.Equal, like, Column("e")), tree);
    }

    [TestMethod]
    public void Parse_TwoLikesAndAnEscape_EscapeBelongsToTheNearer()
    {
        SqlExpression tree = Parse("a LIKE b LIKE c ESCAPE d");

        SqlPatternExpression inner = new(SqlPatternOperator.Like, false, Column("a"), Column("b"), null);
        Assert.AreEqual(new SqlPatternExpression(SqlPatternOperator.Like, false, inner, Column("c"), Column("d")), tree);
    }

    [TestMethod]
    public void Parse_NotIn_IsNegated()
    {
        SqlExpression tree = Parse("a NOT IN (1)");

        Assert.AreEqual(new SqlInListExpression(Column("a"), true, [Integer("1")]), tree);
    }

    /// <summary>Observed: <c>SELECT 1 = 1 = 1</c> is 1, read as <c>(1 = 1) = 1</c>.</summary>
    [TestMethod]
    public void Parse_EqualityThenIn_AssociatesToTheLeft()
    {
        SqlExpression tree = Parse("a = b IN (c)");

        Assert.AreEqual(new SqlInListExpression(Binary(SqlBinaryOperator.Equal, Column("a"), Column("b")), false, [Column("c")]), tree);
    }

    [TestMethod]
    [DataRow("1 NOT 2", "near \"2\": syntax error")]
    [DataRow("1 NOT \"LIKE\" 2", "near \"\"LIKE\"\": syntax error")]
    [DataRow("1 IS NOT DISTINCT 1", "near \"1\": syntax error")]
    [DataRow("1 IS DISTINCT 1", "near \"1\": syntax error")]
    [DataRow("1 IS ;", "near \";\": syntax error")]
    [DataRow("x BETWEEN 1 OR 2;", "near \";\": syntax error")]
    [DataRow("x BETWEEN 1 OR 2 AND 3 OR 4 AND 5)", "near \")\": syntax error")]
    public void Parse_MalformedEqualityOperator_IsSQLitesSyntaxError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("1 NOT")]
    [DataRow("x BETWEEN 1 OR 2")]
    public void Parse_EndingEarly_IsIncompleteInput(string sql)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual("incomplete input", error);
    }
}
