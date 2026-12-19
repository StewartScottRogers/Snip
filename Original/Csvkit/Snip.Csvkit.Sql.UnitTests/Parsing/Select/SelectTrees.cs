using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Select;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>Parses SELECTs for the tests and builds the trees they are compared with.</summary>
internal static class SelectTrees
{
    /// <summary>Parses the whole of <paramref name="sql"/> as one SELECT.</summary>
    /// <param name="sql">The SELECT's text.</param>
    /// <returns>The tree.</returns>
    internal static SqlSelectStatement ParseSelect(string sql) => SqlSelectParser.Parse(sql);

    /// <summary>The message of the <see cref="SqlException"/> parsing <paramref name="sql"/> throws.</summary>
    /// <param name="sql">The SELECT's text.</param>
    /// <returns>The message.</returns>
    internal static string SelectErrorOf(string sql) => Assert.ThrowsExactly<SqlException>(() => ParseSelect(sql)).Message;

    /// <summary>The FROM source of the first core of <paramref name="sql"/>.</summary>
    /// <param name="sql">The SELECT's text, whose body is one core.</param>
    /// <returns>The source.</returns>
    internal static SqlTableSource? FromOf(string sql) => ((SqlSelectCore)ParseSelect(sql).Body).From;

    /// <summary>The result columns of the first core of <paramref name="sql"/>.</summary>
    /// <param name="sql">The SELECT's text, whose body is one core.</param>
    /// <returns>The columns.</returns>
    internal static SqlList<SqlResultColumn> ColumnsOf(string sql) => ((SqlSelectCore)ParseSelect(sql).Body).Columns;

    internal static SqlSelectStatement Statement(SqlSelectBody body) => new([], body, [], null, null);

    internal static SqlSelectCore Core(params SqlResultColumn[] columns) => new(false, [.. columns], null, null, [], null);

    internal static SqlSelectCore CoreFrom(SqlTableSource from, params SqlResultColumn[] columns) => new(false, [.. columns], from, null, [], null);

    internal static SqlExpressionResultColumn Column(SqlExpression expression, string text, string? alias = null) => new(expression, alias, text);

    internal static SqlStarResultColumn Star() => new(null);

    internal static SqlTableReference Table(string name, string? alias = null) => new(new SqlQualifiedName(null, name), alias);

    internal static SqlJoinSource Join(SqlTableSource left, SqlJoinKind kind, SqlTableSource right, SqlExpression? on = null) =>
        new(left, kind, false, right, on, []);

    /// <summary><c>SELECT n</c> for an integer <paramref name="n"/>.</summary>
    /// <param name="n">The integer's text.</param>
    /// <returns>The core.</returns>
    internal static SqlSelectCore SelectInteger(string n) => Core(Column(new SqlLiteralExpression(SqlLiteralKind.Integer, n), n));
}
