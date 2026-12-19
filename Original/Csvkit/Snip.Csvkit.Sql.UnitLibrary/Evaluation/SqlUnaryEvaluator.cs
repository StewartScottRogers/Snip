using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// The prefix operators <c>- + ~ NOT</c> (sqlite.org <c>lang_expr.html</c> section 2). Unary <c>+</c> returns its operand
/// unchanged, text included. Observed from sqlite3 3.50.4: <c>-9223372036854775808</c> is an INTEGER, the negated
/// literal 2^63 read as one number (through any unary <c>+</c>), and negating the hexadecimal literal
/// <c>0x8000000000000000</c> is <c>hex literal too big: -0x8000000000000000</c>.
/// </summary>
internal sealed class SqlUnaryEvaluator(SqlExpressionEvaluator evaluator)
{
    private const string TwoToThe63 = "9223372036854775808";

    /// <summary>Applies the operator to its evaluated operand.</summary>
    internal SqlValue Evaluate(SqlUnaryExpression unary, ISqlEvaluationScope scope) => unary.Operator switch
    {
        SqlUnaryOperator.Negate => Negate(unary.Operand, scope),
        SqlUnaryOperator.Positive => evaluator.Evaluate(unary.Operand, scope),
        SqlUnaryOperator.BitwiseNot => SqlBitwise.Complement(evaluator.Evaluate(unary.Operand, scope)),
        _ => SqlTruth.ToValue(SqlTruth.Not(evaluator.IsTrue(unary.Operand, scope))),
    };

    private static SqlLiteralExpression? LiteralUnder(SqlExpression operand)
    {
        SqlExpression inner = operand;
        while (inner is SqlUnaryExpression { Operator: SqlUnaryOperator.Positive } positive)
        {
            inner = positive.Operand;
        }

        return inner as SqlLiteralExpression;
    }

    private static bool IsTwoToThe63(SqlLiteralExpression literal) =>
        literal.Kind == SqlLiteralKind.Integer && literal.Value.TrimStart('0') == TwoToThe63;

    private static bool IsHexMinimum(SqlLiteralExpression literal) =>
        literal.Kind == SqlLiteralKind.HexInteger && SqlLiteralEvaluator.ParseHex(literal.Value) == long.MinValue;

    private SqlValue Negate(SqlExpression operand, ISqlEvaluationScope scope)
    {
        SqlLiteralExpression? literal = LiteralUnder(operand);
        if (literal is not null && IsTwoToThe63(literal))
        {
            return SqlValue.FromInteger(long.MinValue);
        }

        if (literal is not null && IsHexMinimum(literal))
        {
            throw new SqlException($"hex literal too big: -{literal.Value}");
        }

        return SqlArithmetic.Negate(evaluator.Evaluate(operand, scope));
    }
}
