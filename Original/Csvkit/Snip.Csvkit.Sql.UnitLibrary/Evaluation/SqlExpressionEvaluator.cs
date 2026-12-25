using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// Evaluates an expression's syntax tree to one <see cref="SqlValue"/> as SQLite 3.50.4 does (sqlite.org
/// <c>lang_expr.html</c>, <c>datatype3.html</c>). Columns, parameters, subqueries and aggregates come from the
/// <see cref="ISqlEvaluationScope"/>; scalar functions from the <see cref="SqlFunctionRegistry"/>. Errors are
/// <see cref="SqlException"/>s with SQLite's own text, such as <c>no such function: name</c>.
/// </summary>
public sealed class SqlExpressionEvaluator
{
    private readonly Dictionary<Type, Func<SqlExpression, ISqlEvaluationScope, SqlValue>> evaluatorsByType;

    /// <summary>Creates an evaluator that calls the functions of <paramref name="functions"/>.</summary>
    /// <param name="functions">The functions a call can reach, usually <see cref="SqlFunctionRegistry.BuiltIn"/>.</param>
    public SqlExpressionEvaluator(SqlFunctionRegistry functions)
    {
        ArgumentNullException.ThrowIfNull(functions);
        Functions = new SqlFunctionCallEvaluator(this, functions);
        SqlUnaryEvaluator unary = new(this);
        SqlBinaryEvaluator binary = new(this);
        SqlConditionalEvaluator conditional = new(this);
        SqlInEvaluator membership = new(this);
        SqlPatternEvaluator pattern = new(this, Functions);
        evaluatorsByType = new()
        {
            [typeof(SqlLiteralExpression)] = (node, scope) => SqlLiteralEvaluator.Evaluate((SqlLiteralExpression)node, scope),
            [typeof(SqlColumnExpression)] = (node, scope) => EvaluateOperand(node, scope).Value,
            [typeof(SqlParameterExpression)] = (node, scope) => scope.BindParameter((SqlParameterExpression)node),
            [typeof(SqlUnaryExpression)] = (node, scope) => unary.Evaluate((SqlUnaryExpression)node, scope),
            [typeof(SqlBinaryExpression)] = (node, scope) => binary.Evaluate((SqlBinaryExpression)node, scope),
            [typeof(SqlBetweenExpression)] = (node, scope) => conditional.EvaluateBetween((SqlBetweenExpression)node, scope),
            [typeof(SqlCaseExpression)] = (node, scope) => conditional.EvaluateCase((SqlCaseExpression)node, scope),
            [typeof(SqlCastExpression)] = (node, scope) => EvaluateOperand(node, scope).Value,
            [typeof(SqlCollateExpression)] = (node, scope) => Evaluate(((SqlCollateExpression)node).Operand, scope),
            [typeof(SqlFunctionCallExpression)] = (node, scope) => Functions.Evaluate((SqlFunctionCallExpression)node, scope),
            [typeof(SqlInListExpression)] = (node, scope) => membership.EvaluateList((SqlInListExpression)node, scope),
            [typeof(SqlInSelectExpression)] = (node, scope) => membership.EvaluateSelect((SqlInSelectExpression)node, scope),
            [typeof(SqlInTableExpression)] = (node, scope) => membership.EvaluateTable((SqlInTableExpression)node, scope),
            [typeof(SqlPatternExpression)] = (node, scope) => pattern.Evaluate((SqlPatternExpression)node, scope),
            [typeof(SqlRowValueExpression)] = (_, _) => throw new SqlException("row value misused"),
            [typeof(SqlRaiseExpression)] = (node, scope) => throw Raised((SqlRaiseExpression)node, scope),
            [typeof(SqlSubqueryExpression)] = (node, scope) => EvaluateOperand(node, scope).Value,
            [typeof(SqlExistsExpression)] = (node, scope) => SqlTruth.ToValue(scope.RunSubquery(((SqlExistsExpression)node).Select).Rows.Count > 0),
        };
    }

    /// <summary>Calls the registry's functions for this evaluator.</summary>
    internal SqlFunctionCallEvaluator Functions { get; }

    /// <summary>Evaluates an expression in a scope.</summary>
    /// <param name="expression">The expression.</param>
    /// <param name="scope">The row, parameters and subqueries it is evaluated against.</param>
    /// <returns>Its value.</returns>
    /// <exception cref="SqlException">SQLite would report an error, such as <c>no such column: x</c>.</exception>
    public SqlValue Evaluate(SqlExpression expression, ISqlEvaluationScope scope)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(scope);
        if (!evaluatorsByType.TryGetValue(expression.GetType(), out Func<SqlExpression, ISqlEvaluationScope, SqlValue>? evaluate))
        {
            throw new ArgumentException($"{expression.GetType().Name} is not an expression node this evaluator knows.", nameof(expression));
        }

        return evaluate(expression, scope);
    }

    /// <summary>Evaluates a condition as a WHERE, ON or HAVING clause reads it (<c>lang_expr.html</c> section 14).</summary>
    /// <param name="expression">The condition.</param>
    /// <param name="scope">The row it is evaluated against.</param>
    /// <returns>True, false, or <see langword="null"/> when the condition is NULL.</returns>
    public bool? IsTrue(SqlExpression expression, ISqlEvaluationScope scope) => SqlTruth.IsTrue(Evaluate(expression, scope));

    /// <summary>
    /// Evaluates an expression with the affinity and column collation a comparison needs (<c>datatype3.html</c>
    /// sections 3.2 and 7.1): a column keeps its own; a CAST takes its type's affinity; unary <c>+</c> drops the
    /// affinity but stays a column for collation; COLLATE keeps its operand's; a scalar subquery takes its column's
    /// affinity (observed); anything else has none.
    /// </summary>
    internal SqlOperand EvaluateOperand(SqlExpression expression, ISqlEvaluationScope scope) => expression switch
    {
        SqlColumnExpression column => SqlColumnResolver.Resolve(column, scope),
        SqlCastExpression cast => EvaluateCast(cast, scope),
        SqlSubqueryExpression subquery => SqlSubqueryRows.ToScalar(scope.RunSubquery(subquery.Select), expression),
        _ => EvaluateOtherOperand(expression, scope),
    };

    /// <summary>Evaluates one side of a comparison: a row value, a subquery of two or more columns, or one operand.</summary>
    internal SqlComparand EvaluateComparand(SqlExpression expression, ISqlEvaluationScope scope) => expression switch
    {
        SqlRowValueExpression row => new SqlComparand([.. row.Values.Select(value => EvaluateOperand(value, scope))], true),
        SqlSubqueryExpression subquery => SqlSubqueryRows.ToComparand(scope.RunSubquery(subquery.Select), expression),
        _ => SqlComparand.Scalar(EvaluateOperand(expression, scope)),
    };

    // Observed: the message is any value as text, and NULL is none.
    private SqlRaisedException Raised(SqlRaiseExpression raise, ISqlEvaluationScope scope)
    {
        SqlValue message = raise.Message is null ? SqlValue.Null : SqlCast.Apply(Evaluate(raise.Message, scope), SqlAffinity.Text);
        return new SqlRaisedException(raise.Action, message.IsNull ? string.Empty : message.Text);
    }

    // Unary + and COLLATE pass their operand's column collation through; anything else is a plain value.
    private SqlOperand EvaluateOtherOperand(SqlExpression expression, ISqlEvaluationScope scope) => expression switch
    {
        SqlUnaryExpression { Operator: SqlUnaryOperator.Positive } positive =>
            EvaluateOperand(positive.Operand, scope) with { Expression = expression, Affinity = SqlAffinity.None },
        SqlCollateExpression collate => EvaluateOperand(collate.Operand, scope) with { Expression = expression },
        _ => SqlOperand.Plain(expression, Evaluate(expression, scope)),
    };

    private SqlOperand EvaluateCast(SqlCastExpression cast, ISqlEvaluationScope scope)
    {
        SqlOperand operand = EvaluateOperand(cast.Operand, scope);
        SqlAffinity affinity = SqlCast.AffinityOfTypeName(cast.TypeName);
        return operand with { Expression = cast, Value = SqlCast.Apply(operand.Value, affinity), Affinity = affinity };
    }
}
