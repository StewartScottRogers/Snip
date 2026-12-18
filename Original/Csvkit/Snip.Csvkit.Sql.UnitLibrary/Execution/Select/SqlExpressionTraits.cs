using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// What a result expression carries into a subquery's column, known before any row is read (<c>datatype3.html</c>
/// sections 3.2 and 7.1): its affinity and the collation of the column it is.
/// </summary>
internal static class SqlExpressionTraits
{
    /// <summary>A column's affinity; a CAST's type's; a COLLATE's operand's; else none.</summary>
    internal static SqlAffinity AffinityOf(SqlExpression expression, ISqlEvaluationScope scope) => expression switch
    {
        SqlColumnExpression column => scope.TryResolveColumn(column, out SqlColumnBinding? binding) ? binding.Affinity : SqlAffinity.None,
        SqlCastExpression cast => SqlCast.AffinityOfTypeName(cast.TypeName),
        SqlCollateExpression collate => AffinityOf(collate.Operand, scope),
        _ => SqlAffinity.None,
    };

    /// <summary>The collation of the column the expression is, through unary <c>+</c>, CAST and COLLATE; else null.</summary>
    internal static SqlCollation? ColumnCollationOf(SqlExpression expression, ISqlEvaluationScope scope)
    {
        if (expression is SqlColumnExpression column)
        {
            return scope.TryResolveColumn(column, out SqlColumnBinding? binding) ? binding.Collation : null;
        }

        SqlExpression? operand = PassingOperandOf(expression);
        return operand is null ? null : ColumnCollationOf(operand, scope);
    }

    private static SqlExpression? PassingOperandOf(SqlExpression expression) => expression switch
    {
        SqlUnaryExpression { Operator: SqlUnaryOperator.Positive } positive => positive.Operand,
        SqlCastExpression cast => cast.Operand,
        SqlCollateExpression collate => collate.Operand,
        _ => null,
    };
}
