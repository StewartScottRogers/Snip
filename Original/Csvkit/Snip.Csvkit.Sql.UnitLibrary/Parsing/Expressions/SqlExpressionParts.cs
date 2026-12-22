using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// What each expression node adds to the height of its tree, and which parts it stands on, as SQLite counts them. No page
/// says; each rule is the longest chain the sqlite3 3.50.4 shell takes.
/// </summary>
internal static class SqlExpressionParts
{
    /// <summary>Everything inside the node: subexpressions, an aggregate's ORDER BY and FILTER, and a subquery's SELECT.</summary>
    internal static IEnumerable<object> Of(SqlExpression expression) =>
        [.. SqlExpressionChildren.Of(expression), .. ExpressionsBesideChildren(expression), .. new[] { SelectOf(expression) }.OfType<SqlSelectStatement>()];

    /// <summary>
    /// The parts whose height counts: not a row value's items, BETWEEN's bounds, or an aggregate's ORDER BY and FILTER,
    /// which SQLite holds to the limit on their own.
    /// </summary>
    internal static IEnumerable<object> CountedIn(SqlExpression expression) => expression switch
    {
        SqlRowValueExpression => [],
        SqlBetweenExpression between => [between.Operand],
        SqlFunctionCallExpression call => call.Arguments,
        _ => Of(expression),
    };

    /// <summary>1 for a node, 2 for a negated test (SQLite puts a NOT over it), and 0 for unary <c>+</c> and COLLATE.</summary>
    internal static int AddedHeight(SqlExpression expression) => expression switch
    {
        SqlUnaryExpression { Operator: SqlUnaryOperator.Positive } or SqlCollateExpression => 0,
        _ => IsNegatedTest(expression) ? 2 : 1,
    };

    private static bool IsNegatedTest(SqlExpression expression) => expression switch
    {
        SqlBetweenExpression between => between.IsNegated,
        SqlPatternExpression pattern => pattern.IsNegated,
        SqlInListExpression membership => membership.IsNegated,
        SqlInSelectExpression membership => membership.IsNegated,
        SqlInTableExpression membership => membership.IsNegated,
        _ => false,
    };

    private static SqlSelectStatement? SelectOf(SqlExpression expression) => expression switch
    {
        SqlSubqueryExpression subquery => subquery.Select,
        SqlExistsExpression exists => exists.Select,
        SqlInSelectExpression membership => membership.Select,
        _ => null,
    };

    private static IEnumerable<SqlExpression> ExpressionsBesideChildren(SqlExpression expression) => expression switch
    {
        SqlInTableExpression membership => membership.Arguments ?? [],
        SqlFunctionCallExpression call => ClausesOf(call),
        _ => [],
    };

    private static IEnumerable<SqlExpression> ClausesOf(SqlFunctionCallExpression call) =>
        [.. call.OrderBy.Select(term => term.Expression), .. new[] { call.Filter }.OfType<SqlExpression>()];
}
