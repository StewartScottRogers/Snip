using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// The binary operators (sqlite.org <c>lang_expr.html</c> section 2): AND and OR in three-valued logic (NULL AND false
/// is false, NULL OR true is true), the comparisons, arithmetic, bitwise operators, <c>||</c>, and the extract
/// operators <c>-&gt;</c> and <c>-&gt;&gt;</c>, which call the functions of those names. <c>x IS TRUE</c> and
/// <c>x IS FALSE</c> read x as a boolean (section 14), so <c>2 IS TRUE</c> is 1 and <c>NULL IS FALSE</c> is 0.
/// </summary>
internal sealed class SqlBinaryEvaluator
{
    private readonly SqlExpressionEvaluator evaluator;
    private readonly Dictionary<SqlBinaryOperator, Func<SqlBinaryExpression, ISqlEvaluationScope, SqlValue>> evaluatorsByOperator;

    internal SqlBinaryEvaluator(SqlExpressionEvaluator evaluator)
    {
        this.evaluator = evaluator;
        evaluatorsByOperator = new()
        {
            [SqlBinaryOperator.And] = (binary, scope) => Logical(binary, scope, decisive: false),
            [SqlBinaryOperator.Or] = (binary, scope) => Logical(binary, scope, decisive: true),
            [SqlBinaryOperator.Is] = Identity,
            [SqlBinaryOperator.IsNot] = Identity,
            [SqlBinaryOperator.Concatenate] = (binary, scope) => Concatenate(Left(binary, scope), Right(binary, scope)),
            [SqlBinaryOperator.ExtractJson] = (binary, scope) => Extract("->", binary, scope),
            [SqlBinaryOperator.ExtractValue] = (binary, scope) => Extract("->>", binary, scope),
        };
        foreach (SqlBinaryOperator comparison in new[] { SqlBinaryOperator.Equal, SqlBinaryOperator.NotEqual, SqlBinaryOperator.Less, SqlBinaryOperator.LessOrEqual, SqlBinaryOperator.Greater, SqlBinaryOperator.GreaterOrEqual })
        {
            evaluatorsByOperator[comparison] = Compare;
        }

        foreach (SqlBinaryOperator arithmetic in new[] { SqlBinaryOperator.Add, SqlBinaryOperator.Subtract, SqlBinaryOperator.Multiply, SqlBinaryOperator.Divide, SqlBinaryOperator.Remainder })
        {
            evaluatorsByOperator[arithmetic] = (binary, scope) => SqlArithmetic.Apply(binary.Operator, Left(binary, scope), Right(binary, scope));
        }

        foreach (SqlBinaryOperator bitwise in new[] { SqlBinaryOperator.BitwiseAnd, SqlBinaryOperator.BitwiseOr, SqlBinaryOperator.ShiftLeft, SqlBinaryOperator.ShiftRight })
        {
            evaluatorsByOperator[bitwise] = (binary, scope) => SqlBitwise.Apply(binary.Operator, Left(binary, scope), Right(binary, scope));
        }
    }

    /// <summary>Applies the operator to its operands.</summary>
    internal SqlValue Evaluate(SqlBinaryExpression binary, ISqlEvaluationScope scope) => evaluatorsByOperator[binary.Operator](binary, scope);

    /// <summary><c>||</c>: both operands as text, joined; NULL when either is NULL.</summary>
    private static SqlValue Concatenate(SqlValue left, SqlValue right) =>
        left.IsNull || right.IsNull ? SqlValue.Null : SqlValue.FromText(SqlCast.ToText(left).Text + SqlCast.ToText(right).Text);

    private SqlValue Left(SqlBinaryExpression binary, ISqlEvaluationScope scope) => evaluator.Evaluate(binary.Left, scope);

    private SqlValue Right(SqlBinaryExpression binary, ISqlEvaluationScope scope) => evaluator.Evaluate(binary.Right, scope);

    /// <summary>AND (decisive false) or OR (decisive true): the decisive value if either side has it, else NULL if either is NULL.</summary>
    private SqlValue Logical(SqlBinaryExpression binary, ISqlEvaluationScope scope, bool decisive)
    {
        bool? left = evaluator.IsTrue(binary.Left, scope);
        if (left == decisive)
        {
            return SqlTruth.ToValue(decisive);
        }

        bool? right = evaluator.IsTrue(binary.Right, scope);
        if (right == decisive)
        {
            return SqlTruth.ToValue(decisive);
        }

        return SqlTruth.ToValue(left is null || right is null ? null : !decisive);
    }

    private SqlValue Compare(SqlBinaryExpression binary, ISqlEvaluationScope scope)
    {
        SqlComparand left = evaluator.EvaluateComparand(binary.Left, scope);
        SqlComparand right = evaluator.EvaluateComparand(binary.Right, scope);
        return SqlTruth.ToValue(SqlComparison.Apply(binary.Operator, left, right));
    }

    private SqlValue Identity(SqlBinaryExpression binary, ISqlEvaluationScope scope)
    {
        if (!SqlColumnResolver.IsBooleanLiteral(binary.Right, scope, out bool truth))
        {
            return Compare(binary, scope);
        }

        bool matches = evaluator.IsTrue(binary.Left, scope) == truth;
        return SqlTruth.ToValue(binary.Operator == SqlBinaryOperator.Is ? matches : !matches);
    }

    private SqlValue Extract(string functionName, SqlBinaryExpression binary, ISqlEvaluationScope scope) =>
        evaluator.Functions.Invoke(functionName, functionName, [Left(binary, scope), Right(binary, scope)], $"no such function: {functionName}");
}
