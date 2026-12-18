using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// A column's DEFAULT (sqlite.org <c>lang_createtable.html</c>, "The DEFAULT clause", SQLite 3.50.4): a literal, a
/// signed number, or an expression in parentheses. The rest is observed from the pinned sqlite3 3.50.4 shell, each row
/// with the value <c>INSERT INTO t DEFAULT VALUES</c> stored (<c>DEFAULT abc</c> stores the text abc).
/// </summary>
[TestClass]
public sealed class SqlDefaultValueParserTests
{
    private static SqlExpression DefaultOf(string column) =>
        ((SqlDefaultColumnConstraint)ParseColumn(column).Constraints[0]).Value;

    [TestMethod]
    [DataRow("a DEFAULT 0", SqlLiteralKind.Integer, "0")]
    [DataRow("a DEFAULT 1.5e3", SqlLiteralKind.Real, "1.5e3")]
    [DataRow("a DEFAULT 0x10", SqlLiteralKind.HexInteger, "0x10")]
    [DataRow("a DEFAULT 'x'", SqlLiteralKind.String, "x")]
    [DataRow("a DEFAULT x'01'", SqlLiteralKind.Blob, "01")]
    [DataRow("a DEFAULT null", SqlLiteralKind.Null, "NULL")]
    [DataRow("a DEFAULT current_time", SqlLiteralKind.CurrentTime, "CURRENT_TIME")]
    [DataRow("a DEFAULT CURRENT_DATE", SqlLiteralKind.CurrentDate, "CURRENT_DATE")]
    [DataRow("a DEFAULT CURRENT_TIMESTAMP", SqlLiteralKind.CurrentTimestamp, "CURRENT_TIMESTAMP")]
    public void Parse_Literal_IsTheLiteral(string column, SqlLiteralKind kind, string value)
    {
        SqlExpression tree = DefaultOf(column);

        Assert.AreEqual(new SqlLiteralExpression(kind, value), tree);
    }

    /// <summary>Observed: abc, "abc", key and "true" store as text; TRUE and false store as 1 and 0.</summary>
    [TestMethod]
    [DataRow("a DEFAULT abc", SqlLiteralKind.String, "abc")]
    [DataRow("a DEFAULT \"abc\"", SqlLiteralKind.String, "abc")]
    [DataRow("a DEFAULT [abc]", SqlLiteralKind.String, "abc")]
    [DataRow("a DEFAULT key", SqlLiteralKind.String, "key")]
    [DataRow("a DEFAULT \"true\"", SqlLiteralKind.String, "true")]
    [DataRow("a DEFAULT TRUE", SqlLiteralKind.Integer, "1")]
    [DataRow("a DEFAULT true", SqlLiteralKind.Integer, "1")]
    [DataRow("a DEFAULT false", SqlLiteralKind.Integer, "0")]
    [DataRow("a DEFAULT \"false\"", SqlLiteralKind.String, "false")]
    public void Parse_Name_IsItsTextOrABoolean(string column, SqlLiteralKind kind, string value)
    {
        SqlExpression tree = DefaultOf(column);

        Assert.AreEqual(new SqlLiteralExpression(kind, value), tree);
    }

    /// <summary>Observed: <c>- 1</c> stores -1, <c>-'x'</c> 0, <c>+'x'</c> 'x', <c>-x'01'</c> 0, <c>-null</c> NULL.</summary>
    [TestMethod]
    public void Parse_Signed_IsAUnaryOverTheLiteral()
    {
        Assert.AreEqual(Unary(SqlUnaryOperator.Negate, Integer("1")), DefaultOf("a DEFAULT - 1"));
        Assert.AreEqual(Unary(SqlUnaryOperator.Negate, Text("x")), DefaultOf("a DEFAULT -'x'"));
        Assert.AreEqual(Unary(SqlUnaryOperator.Positive, Text("x")), DefaultOf("a DEFAULT +'x'"));
        Assert.AreEqual(Unary(SqlUnaryOperator.Negate, new SqlLiteralExpression(SqlLiteralKind.Blob, "01")), DefaultOf("a DEFAULT -x'01'"));
        Assert.AreEqual(Unary(SqlUnaryOperator.Negate, Null()), DefaultOf("a DEFAULT -null"));
    }

    [TestMethod]
    public void Parse_Parenthesized_IsTheExpression()
    {
        SqlExpression tree = DefaultOf("a DEFAULT (1+2)");

        Assert.AreEqual(Binary(SqlBinaryOperator.Add, Integer("1"), Integer("2")), tree);
    }

    /// <summary>Observed: <c>DEFAULT 0 NOT NULL</c> stores 0 and keeps NOT NULL; <c>DEFAULT 'x' COLLATE nocase</c> parses.</summary>
    [TestMethod]
    public void Parse_LiteralThenConstraint_EndsTheDefaultAtTheLiteral()
    {
        SqlColumnDefinition definition = ParseColumn("a DEFAULT 0 NOT NULL DEFAULT 'x' COLLATE nocase");

        SqlColumnConstraint[] constraints =
        [
            new SqlDefaultColumnConstraint(null, Integer("0")),
            new SqlNotNullColumnConstraint(null, null),
            new SqlDefaultColumnConstraint(null, Text("x")),
            new SqlCollateColumnConstraint(null, "nocase"),
        ];
        Assert.AreEqual(new SqlList<SqlColumnConstraint>(constraints), definition.Constraints);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE t(a default 1+2)", "near \"+\": syntax error")]
    [DataRow("CREATE TABLE t(a default ?)", "near \"?\": syntax error")]
    [DataRow("CREATE TABLE t(a default -abc)", "near \"abc\": syntax error")]
    [DataRow("CREATE TABLE t(a default - - 1)", "near \"-\": syntax error")]
    [DataRow("CREATE TABLE t(a default select)", "near \"select\": syntax error")]
    [DataRow("CREATE TABLE t(a default)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a default (select 1))", "near \"select\": syntax error")]
    [DataRow("CREATE TABLE z(a default (values(1)))", "near \"values\": syntax error")]
    [DataRow("CREATE TABLE z(a default (with x as (select 1) select 1))", "near \"x\": syntax error")]
    [DataRow("CREATE TABLE z(a default 'x' 'y')", "near \"'y'\": syntax error")]
    [DataRow("CREATE TABLE z(a default 1 collate)", "near \")\": syntax error")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
