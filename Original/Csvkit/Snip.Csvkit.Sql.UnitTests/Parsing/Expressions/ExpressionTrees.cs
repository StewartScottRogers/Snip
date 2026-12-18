using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>Parses expressions for the tests and builds the trees they are compared with.</summary>
internal static class ExpressionTrees
{
    /// <summary>Parses the whole of <paramref name="sql"/> as one expression, subqueries by <see cref="SubquerySelectParser"/>.</summary>
    /// <param name="sql">The expression's text.</param>
    /// <returns>The tree.</returns>
    internal static SqlExpression Parse(string sql) => SqlExpressionParser.Parse(sql, new SubquerySelectParser());

    /// <summary>The message of the <see cref="SqlException"/> parsing <paramref name="sql"/> throws.</summary>
    /// <param name="sql">The expression's text.</param>
    /// <returns>The message.</returns>
    internal static string ErrorOf(string sql) => Assert.ThrowsExactly<SqlException>(() => Parse(sql)).Message;

    /// <summary>A parser over <paramref name="sql"/>, for tests that read part of the text.</summary>
    /// <param name="sql">The text.</param>
    /// <returns>The parser.</returns>
    internal static SqlExpressionParser ParserOver(string sql) => new(new SqlTokenCursor(sql), new SubquerySelectParser());

    internal static SqlLiteralExpression Integer(string value) => new(SqlLiteralKind.Integer, value);

    internal static SqlLiteralExpression Text(string value) => new(SqlLiteralKind.String, value);

    internal static SqlLiteralExpression Null() => new(SqlLiteralKind.Null, "NULL");

    internal static SqlColumnExpression Column(string name) => new(null, null, name, false);

    internal static SqlBinaryExpression Binary(SqlBinaryOperator binary, SqlExpression left, SqlExpression right) => new(binary, left, right);

    internal static SqlUnaryExpression Unary(SqlUnaryOperator unary, SqlExpression operand) => new(unary, operand);

    internal static SqlFunctionCallExpression Call(string name, params SqlExpression[] arguments) => new(name, false, false, [.. arguments], [], null);

    /// <summary>The SELECT <see cref="SubquerySelectParser"/> gives for <c>SELECT expression</c>.</summary>
    /// <param name="expression">The one result column's expression.</param>
    /// <param name="text">The expression as written.</param>
    /// <returns>The SELECT.</returns>
    internal static SqlSelectStatement Select(SqlExpression expression, string text) =>
        new([], new SqlSelectCore(false, [new SqlExpressionResultColumn(expression, null, text)], null, null, [], null), [], null, null);
}
