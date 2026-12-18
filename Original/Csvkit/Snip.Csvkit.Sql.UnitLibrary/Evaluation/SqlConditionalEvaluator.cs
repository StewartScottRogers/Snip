using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// BETWEEN (sqlite.org <c>lang_expr.html</c> section 6) and CASE (section 7). <c>x BETWEEN y AND z</c> is
/// <c>x &gt;= y AND x &lt;= z</c> with x evaluated once, each comparison applying its own affinity and collation. CASE
/// takes the first WHEN that is true, or that equals its base expression as <c>=</c> would (a NULL base matches none);
/// it evaluates only what it needs.
/// </summary>
internal sealed class SqlConditionalEvaluator(SqlExpressionEvaluator evaluator)
{
    /// <summary><c>x [NOT] BETWEEN y AND z</c>, in three-valued logic.</summary>
    internal SqlValue EvaluateBetween(SqlBetweenExpression between, ISqlEvaluationScope scope)
    {
        SqlComparand operand = evaluator.EvaluateComparand(between.Operand, scope);
        bool? atLeast = SqlComparison.Apply(SqlBinaryOperator.GreaterOrEqual, operand, evaluator.EvaluateComparand(between.Lower, scope));
        bool? atMost = SqlComparison.Apply(SqlBinaryOperator.LessOrEqual, operand, evaluator.EvaluateComparand(between.Upper, scope));
        bool? within = atLeast == false || atMost == false ? false : atLeast is null || atMost is null ? null : true;
        return SqlTruth.ToValue(between.IsNegated ? SqlTruth.Not(within) : within);
    }

    /// <summary><c>CASE [base] WHEN ... THEN ... [ELSE ...] END</c>.</summary>
    internal SqlValue EvaluateCase(SqlCaseExpression caseExpression, ISqlEvaluationScope scope)
    {
        SqlCaseBranch? chosen = caseExpression.Operand is null
            ? caseExpression.Branches.FirstOrDefault(branch => evaluator.IsTrue(branch.When, scope) == true)
            : FirstEqualBranch(caseExpression, evaluator.EvaluateOperand(caseExpression.Operand, scope), scope);
        SqlExpression? result = chosen is not null ? chosen.Then : caseExpression.Else;
        return result is null ? SqlValue.Null : evaluator.Evaluate(result, scope);
    }

    private SqlCaseBranch? FirstEqualBranch(SqlCaseExpression caseExpression, SqlOperand baseOperand, ISqlEvaluationScope scope) =>
        baseOperand.Value.IsNull
            ? null
            : caseExpression.Branches.FirstOrDefault(branch => SqlComparison.Compare(baseOperand, evaluator.EvaluateOperand(branch.When, scope)) == 0);
}
