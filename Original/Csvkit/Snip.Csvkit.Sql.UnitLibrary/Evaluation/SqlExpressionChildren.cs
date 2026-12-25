using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// The direct subexpressions of an expression node, left to right as written. A subquery's own expressions are not
/// among them: they belong to another statement.
/// </summary>
internal static class SqlExpressionChildren
{
    private static readonly Dictionary<Type, Func<SqlExpression, IEnumerable<SqlExpression?>>> ChildrenByType = new()
    {
        [typeof(SqlBinaryExpression)] = node => [((SqlBinaryExpression)node).Left, ((SqlBinaryExpression)node).Right],
        [typeof(SqlUnaryExpression)] = node => [((SqlUnaryExpression)node).Operand],
        [typeof(SqlCastExpression)] = node => [((SqlCastExpression)node).Operand],
        [typeof(SqlCollateExpression)] = node => [((SqlCollateExpression)node).Operand],
        [typeof(SqlBetweenExpression)] = node => Between((SqlBetweenExpression)node),
        [typeof(SqlCaseExpression)] = node => Case((SqlCaseExpression)node),
        [typeof(SqlFunctionCallExpression)] = node => ((SqlFunctionCallExpression)node).Arguments,
        [typeof(SqlInListExpression)] = node => [((SqlInListExpression)node).Operand, .. ((SqlInListExpression)node).Values],
        [typeof(SqlInSelectExpression)] = node => [((SqlInSelectExpression)node).Operand],
        [typeof(SqlInTableExpression)] = node => [((SqlInTableExpression)node).Operand],
        [typeof(SqlPatternExpression)] = node => Pattern((SqlPatternExpression)node),
        [typeof(SqlRaiseExpression)] = node => [((SqlRaiseExpression)node).Message],
        [typeof(SqlRowValueExpression)] = node => ((SqlRowValueExpression)node).Values,
    };

    /// <summary>The node's subexpressions; none for a literal, column, parameter or subquery.</summary>
    internal static IEnumerable<SqlExpression> Of(SqlExpression expression) =>
        ChildrenByType.TryGetValue(expression.GetType(), out Func<SqlExpression, IEnumerable<SqlExpression?>>? children)
            ? children(expression).OfType<SqlExpression>()
            : [];

    private static IEnumerable<SqlExpression?> Between(SqlBetweenExpression between) => [between.Operand, between.Lower, between.Upper];

    private static IEnumerable<SqlExpression?> Case(SqlCaseExpression caseExpression) =>
        [caseExpression.Operand, .. caseExpression.Branches.SelectMany(branch => new[] { branch.When, branch.Then }), caseExpression.Else];

    private static IEnumerable<SqlExpression?> Pattern(SqlPatternExpression pattern) => [pattern.Operand, pattern.Pattern, pattern.Escape];
}
