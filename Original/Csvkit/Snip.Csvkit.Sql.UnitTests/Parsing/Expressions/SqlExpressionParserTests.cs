using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// Operator precedence and associativity, from the operator table of sqlite.org <c>lang_expr.html</c> section 2 (SQLite
/// 3.50.4), highest first: prefix <c>~ + -</c>; postfix COLLATE; <c>|| -&gt; -&gt;&gt;</c>; <c>* / %</c>; <c>+ -</c>;
/// <c>&amp; | &lt;&lt; &gt;&gt;</c>; ESCAPE; <c>&lt; &gt; &lt;= &gt;=</c>; the equality level; <c>NOT</c>; <c>AND</c>;
/// <c>OR</c>. "Operators with no [expr] adjunct are binary and left-associative."
/// </summary>
[TestClass]
public sealed class SqlExpressionParserTests
{
    [TestMethod]
    public void Parse_MultiplyAfterAdd_BindsTighter()
    {
        SqlExpression tree = Parse("1+2*3");

        Assert.AreEqual(Binary(SqlBinaryOperator.Add, Integer("1"), Binary(SqlBinaryOperator.Multiply, Integer("2"), Integer("3"))), tree);
    }

    [TestMethod]
    public void Parse_AndAfterOr_BindsTighter()
    {
        SqlExpression tree = Parse("a OR b AND c");

        Assert.AreEqual(Binary(SqlBinaryOperator.Or, Column("a"), Binary(SqlBinaryOperator.And, Column("b"), Column("c"))), tree);
    }

    [TestMethod]
    public void Parse_NotBeforeEquality_NegatesTheComparison()
    {
        SqlExpression tree = Parse("NOT a = b");

        Assert.AreEqual(Unary(SqlUnaryOperator.Not, Binary(SqlBinaryOperator.Equal, Column("a"), Column("b"))), tree);
    }

    [TestMethod]
    public void Parse_ConcatenateBeforeAdd_BindsTighter()
    {
        SqlExpression tree = Parse("a || b + 1");

        Assert.AreEqual(Binary(SqlBinaryOperator.Add, Binary(SqlBinaryOperator.Concatenate, Column("a"), Column("b")), Integer("1")), tree);
    }

    [TestMethod]
    [DataRow("a OR b OR c", SqlBinaryOperator.Or, SqlBinaryOperator.Or)]
    [DataRow("a AND b AND c", SqlBinaryOperator.And, SqlBinaryOperator.And)]
    [DataRow("a = b == c", SqlBinaryOperator.Equal, SqlBinaryOperator.Equal)]
    [DataRow("a <> b != c", SqlBinaryOperator.NotEqual, SqlBinaryOperator.NotEqual)]
    [DataRow("a < b <= c", SqlBinaryOperator.Less, SqlBinaryOperator.LessOrEqual)]
    [DataRow("a > b >= c", SqlBinaryOperator.Greater, SqlBinaryOperator.GreaterOrEqual)]
    [DataRow("a & b | c", SqlBinaryOperator.BitwiseAnd, SqlBinaryOperator.BitwiseOr)]
    [DataRow("a << b >> c", SqlBinaryOperator.ShiftLeft, SqlBinaryOperator.ShiftRight)]
    [DataRow("a + b - c", SqlBinaryOperator.Add, SqlBinaryOperator.Subtract)]
    [DataRow("a - b + c", SqlBinaryOperator.Subtract, SqlBinaryOperator.Add)]
    [DataRow("a * b / c", SqlBinaryOperator.Multiply, SqlBinaryOperator.Divide)]
    [DataRow("a / b % c", SqlBinaryOperator.Divide, SqlBinaryOperator.Remainder)]
    [DataRow("a || b -> c", SqlBinaryOperator.Concatenate, SqlBinaryOperator.ExtractJson)]
    [DataRow("a -> b ->> c", SqlBinaryOperator.ExtractJson, SqlBinaryOperator.ExtractValue)]
    public void Parse_TwoOperatorsOfOneLevel_AssociateToTheLeft(string sql, SqlBinaryOperator first, SqlBinaryOperator second)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(Binary(second, Binary(first, Column("a"), Column("b")), Column("c")), tree);
    }

    [TestMethod]
    [DataRow("a OR b AND c", SqlBinaryOperator.Or, SqlBinaryOperator.And, DisplayName = "AND over OR")]
    [DataRow("a AND b = c", SqlBinaryOperator.And, SqlBinaryOperator.Equal, DisplayName = "Equality over AND")]
    [DataRow("a = b < c", SqlBinaryOperator.Equal, SqlBinaryOperator.Less, DisplayName = "Comparison over equality")]
    [DataRow("a IS b < c", SqlBinaryOperator.Is, SqlBinaryOperator.Less, DisplayName = "Comparison over IS")]
    [DataRow("a < b & c", SqlBinaryOperator.Less, SqlBinaryOperator.BitwiseAnd, DisplayName = "Bitwise over comparison")]
    [DataRow("a | b + c", SqlBinaryOperator.BitwiseOr, SqlBinaryOperator.Add, DisplayName = "Additive over bitwise")]
    [DataRow("a - b % c", SqlBinaryOperator.Subtract, SqlBinaryOperator.Remainder, DisplayName = "Multiplicative over additive")]
    [DataRow("a * b || c", SqlBinaryOperator.Multiply, SqlBinaryOperator.Concatenate, DisplayName = "Concatenation over multiplicative")]
    [DataRow("a / b ->> c", SqlBinaryOperator.Divide, SqlBinaryOperator.ExtractValue, DisplayName = "Extract over multiplicative")]
    public void Parse_LowerThenHigherOperator_GroupsTheHigherOne(string sql, SqlBinaryOperator lower, SqlBinaryOperator higher)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(Binary(lower, Column("a"), Binary(higher, Column("b"), Column("c"))), tree);
    }

    [TestMethod]
    [DataRow("-a || b", SqlUnaryOperator.Negate)]
    [DataRow("+a || b", SqlUnaryOperator.Positive)]
    [DataRow("~a || b", SqlUnaryOperator.BitwiseNot)]
    public void Parse_PrefixOperator_BindsTighterThanConcatenation(string sql, SqlUnaryOperator prefix)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(Binary(SqlBinaryOperator.Concatenate, Unary(prefix, Column("a")), Column("b")), tree);
    }

    [TestMethod]
    public void Parse_PrefixOperators_Nest()
    {
        SqlExpression tree = Parse("- - ~a");

        Assert.AreEqual(Unary(SqlUnaryOperator.Negate, Unary(SqlUnaryOperator.Negate, Unary(SqlUnaryOperator.BitwiseNot, Column("a")))), tree);
    }

    /// <summary>The section 2 table puts the prefix operators above COLLATE.</summary>
    [TestMethod]
    public void Parse_CollateAfterPrefix_AppliesToTheNegation()
    {
        SqlExpression tree = Parse("-a COLLATE nocase");

        Assert.AreEqual(new SqlCollateExpression(Unary(SqlUnaryOperator.Negate, Column("a")), "nocase"), tree);
    }

    /// <summary>Observed: <c>SELECT 2 + 3 COLLATE x * 2</c> is 8 in the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    public void Parse_CollateBetweenOperators_BindsToTheOperandBeforeIt()
    {
        SqlExpression tree = Parse("2 + 3 COLLATE x * 2");

        SqlExpression product = Binary(SqlBinaryOperator.Multiply, new SqlCollateExpression(Integer("3"), "x"), Integer("2"));
        Assert.AreEqual(Binary(SqlBinaryOperator.Add, Integer("2"), product), tree);
    }

    [TestMethod]
    public void Parse_CollateTwice_NestsToTheLeft()
    {
        SqlExpression tree = Parse("a COLLATE binary COLLATE \"nocase\"");

        Assert.AreEqual(new SqlCollateExpression(new SqlCollateExpression(Column("a"), "binary"), "nocase"), tree);
    }

    [TestMethod]
    public void Parse_NotBeforeAnd_NegatesOnlyItsOperand()
    {
        SqlExpression tree = Parse("NOT a AND b");

        Assert.AreEqual(Binary(SqlBinaryOperator.And, Unary(SqlUnaryOperator.Not, Column("a")), Column("b")), tree);
    }

    [TestMethod]
    public void Parse_NotNot_NegatesTwice()
    {
        SqlExpression tree = Parse("NOT NOT a");

        Assert.AreEqual(Unary(SqlUnaryOperator.Not, Unary(SqlUnaryOperator.Not, Column("a"))), tree);
    }

    /// <summary>Observed: <c>SELECT - NOT 0 = 1</c> is -1 and <c>SELECT 1 + NOT 0</c> is 2 in the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    public void Parse_NotAfterAnotherOperator_TakesTheEqualityLevel()
    {
        SqlExpression tree = Parse("- NOT 0 = 1");

        Assert.AreEqual(Unary(SqlUnaryOperator.Negate, Unary(SqlUnaryOperator.Not, Binary(SqlBinaryOperator.Equal, Integer("0"), Integer("1")))), tree);
    }

    [TestMethod]
    public void Parse_Parentheses_OverridePrecedence()
    {
        SqlExpression tree = Parse("(1+2)*3");

        Assert.AreEqual(Binary(SqlBinaryOperator.Multiply, Binary(SqlBinaryOperator.Add, Integer("1"), Integer("2")), Integer("3")), tree);
    }

    [TestMethod]
    public void Parse_CommentsBetweenTokens_AreSkipped()
    {
        SqlExpression tree = Parse("1 /* c */ + -- d\n 2");

        Assert.AreEqual(Binary(SqlBinaryOperator.Add, Integer("1"), Integer("2")), tree);
    }

    [TestMethod]
    public void Parse_QuotedIdentifiersSpelledLikeOperators_AreColumns()
    {
        SqlExpression tree = Parse("\"OR\" OR \"AND\"");

        SqlColumnExpression or = new(null, null, "OR", true);
        SqlColumnExpression and = new(null, null, "AND", true);
        Assert.AreEqual(Binary(SqlBinaryOperator.Or, or, and), tree);
    }

    /// <summary>Observed: <c>SELECT 1 + )</c> and <c>SELECT 1 1</c> in the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("1 + )", "near \")\": syntax error")]
    [DataRow("1 1", "near \"1\": syntax error")]
    [DataRow("1 ESCAPE 2", "near \"ESCAPE\": syntax error")]
    [DataRow("a.b.c.d", "near \".\": syntax error")]
    [DataRow("'x' || 'it''s' 'it''s'", "near \"'it''s'\": syntax error")]
    public void Parse_ATokenThatCannotContinue_IsSQLitesSyntaxErrorNearIt(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    /// <summary>Observed: <c>SELECT 1 +</c>, <c>SELECT (1</c> and <c>SELECT x BETWEEN 1</c> each end in <c>incomplete input</c>.</summary>
    [TestMethod]
    [DataRow("1 +")]
    [DataRow("(1")]
    [DataRow("x BETWEEN 1")]
    [DataRow("")]
    public void Parse_TextEndingEarly_IsIncompleteInput(string sql)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual("incomplete input", error);
    }

    /// <summary>Observed: <c>SELECT 1 + @</c> reports the unrecognized token, which is the next token SQLite reads.</summary>
    [TestMethod]
    public void Parse_UnrecognizedTokenWhereAnOperandIsWanted_IsTheLexersError()
    {
        string error = ErrorOf("1 + @");

        Assert.AreEqual("unrecognized token: \"@\"", error);
    }

    [TestMethod]
    public void Parse_SyntaxErrorBeforeAnUnrecognizedToken_IsReportedFirst()
    {
        string error = ErrorOf("1 + ) @");

        Assert.AreEqual("near \")\": syntax error", error);
    }

    [TestMethod]
    public void ParseExpression_ATokenThatCannotContinue_StopsBeforeIt()
    {
        SqlExpressionParser parser = ParserOver("a + 1 AS x");

        SqlExpression tree = parser.ParseExpression();

        Assert.AreEqual(Binary(SqlBinaryOperator.Add, Column("a"), Integer("1")), tree);
        Assert.IsTrue(parser.Cursor.IsKeyword("AS"));
    }

    [TestMethod]
    public void ParseExpressionList_CommaSeparated_GivesEachInOrder()
    {
        SqlExpressionParser parser = ParserOver("a, 1, b");

        SqlList<SqlExpression> list = parser.ParseExpressionList();

        Assert.AreEqual<SqlList<SqlExpression>>([Column("a"), Integer("1"), Column("b")], list);
    }

    [TestMethod]
    [DataRow("a", SqlSortDirection.Ascending, SqlNullsOrder.Default)]
    [DataRow("a ASC", SqlSortDirection.Ascending, SqlNullsOrder.Default)]
    [DataRow("a DESC", SqlSortDirection.Descending, SqlNullsOrder.Default)]
    [DataRow("a NULLS FIRST", SqlSortDirection.Ascending, SqlNullsOrder.First)]
    [DataRow("a desc nulls last", SqlSortDirection.Descending, SqlNullsOrder.Last)]
    public void ParseOrderingTerm_DirectionAndNulls_AreRead(string sql, SqlSortDirection direction, SqlNullsOrder nulls)
    {
        SqlExpressionParser parser = ParserOver(sql);

        SqlOrderingTerm term = parser.ParseOrderingTerm();

        Assert.AreEqual(new SqlOrderingTerm(Column("a"), direction, nulls), term);
        Assert.AreEqual(SqlTokenKind.EndOfInput, parser.Cursor.Current.Kind);
    }

    [TestMethod]
    public void ParseOrderingTerm_NullsWithoutFirstOrLast_IsASyntaxError()
    {
        SqlExpressionParser parser = ParserOver("a NULLS x");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => parser.ParseOrderingTerm());

        Assert.AreEqual("near \"x\": syntax error", error.Message);
    }

    [TestMethod]
    public void ParseTypeName_AKeywordItIsToldEndsIt_StopsBeforeIt()
    {
        SqlExpressionParser parser = ParserOver("TEXT GENERATED ALWAYS");

        string typeName = parser.ParseTypeName(new HashSet<string> { "GENERATED" });

        Assert.AreEqual("TEXT", typeName);
        Assert.IsTrue(parser.Cursor.IsKeyword("GENERATED"));
    }

    [TestMethod]
    public void Constructor_NoCursor_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlExpressionParser(null!, new SubquerySelectParser()));
    }

    [TestMethod]
    public void Constructor_NoSelectParser_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlExpressionParser(new SqlTokenCursor("1"), null!));
    }

    [TestMethod]
    public void Constructor_Always_ExposesItsCursorAndSelectParser()
    {
        SqlTokenCursor cursor = new("1");
        SubquerySelectParser selectParser = new();

        SqlExpressionParser parser = new(cursor, selectParser);

        Assert.AreSame(cursor, parser.Cursor);
        Assert.AreSame(selectParser, parser.SelectParser);
    }
}
