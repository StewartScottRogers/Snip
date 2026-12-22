using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// The expressions that count towards the height of a subquery's SELECT (observed from the sqlite3 3.50.4 shell): the
/// result columns, WHERE, GROUP BY, HAVING and VALUES of each of its parts, and ORDER BY. FROM, ON and WITH do not count.
/// </summary>
internal static class SqlSelectExpressions
{
    /// <summary>The expressions, LIMIT and OFFSET left out: they stand under a node of their own.</summary>
    internal static IEnumerable<SqlExpression> Of(SqlSelectStatement select) =>
        [.. PartsOf(select.Body).SelectMany(OfPart), .. select.OrderBy.Select(term => term.Expression)];

    // Compound operators nest to the left, so this walks down the left sides.
    private static IEnumerable<SqlSelectBody> PartsOf(SqlSelectBody body)
    {
        while (body is SqlCompoundSelect compound)
        {
            yield return compound.Right;
            body = compound.Left;
        }

        yield return body;
    }

    private static IEnumerable<SqlExpression> OfPart(SqlSelectBody part) =>
        part is SqlSelectCore core ? OfCore(core) : ((SqlValuesBody)part).Rows.SelectMany(row => row);

    private static IEnumerable<SqlExpression> OfCore(SqlSelectCore core) =>
    [
        .. core.Columns.OfType<SqlExpressionResultColumn>().Select(column => column.Expression),
        .. core.GroupBy,
        .. new[] { core.Where, core.Having }.OfType<SqlExpression>(),
    ];
}
