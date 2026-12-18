using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// <c>+ - * / %</c> and prefix <c>-</c> (sqlite.org <c>lang_expr.html</c> section 2). TEXT and BLOB operands are read by
/// their numeric prefix. Two INTEGERs give an INTEGER unless the result overflows 64 bits, which gives a REAL; integer
/// division truncates toward zero; dividing by zero gives NULL. <c>%</c> casts both operands to INTEGER, and its result
/// is a REAL when either operand was one (observed, sqlite3 3.50.4: <c>5.5%2</c> is 1.0).
/// </summary>
internal static class SqlArithmetic
{
    private const double TwoToThe63 = 9223372036854775808.0;

    /// <summary>Applies an arithmetic operator; NULL when either operand is NULL.</summary>
    internal static SqlValue Apply(SqlBinaryOperator arithmeticOperator, SqlValue left, SqlValue right)
    {
        if (left.IsNull || right.IsNull)
        {
            return SqlValue.Null;
        }

        SqlValue leftNumber = SqlCast.ToNumber(left);
        SqlValue rightNumber = SqlCast.ToNumber(right);
        if (arithmeticOperator == SqlBinaryOperator.Remainder)
        {
            return Remainder(leftNumber, rightNumber);
        }

        return leftNumber.StorageClass == SqlStorageClass.Integer && rightNumber.StorageClass == SqlStorageClass.Integer
            ? ApplyToIntegers(arithmeticOperator, leftNumber.Integer, rightNumber.Integer)
            : ApplyToReals(arithmeticOperator, AsReal(leftNumber), AsReal(rightNumber));
    }

    /// <summary>Prefix <c>-</c>: the negated number; -(-9223372036854775808) overflows to a REAL.</summary>
    internal static SqlValue Negate(SqlValue operand)
    {
        SqlValue number = SqlCast.ToNumber(operand);
        return number.StorageClass switch
        {
            SqlStorageClass.Null => number,
            SqlStorageClass.Integer => number.Integer == long.MinValue ? SqlValue.FromReal(TwoToThe63) : SqlValue.FromInteger(-number.Integer),
            _ => SqlValue.FromReal(-number.Real),
        };
    }

    private static SqlValue ApplyToIntegers(SqlBinaryOperator arithmeticOperator, long left, long right)
    {
        long result;
        bool overflowed = arithmeticOperator switch
        {
            SqlBinaryOperator.Add => AddOverflows(left, right, out result),
            SqlBinaryOperator.Subtract => SubtractOverflows(left, right, out result),
            SqlBinaryOperator.Multiply => MultiplyOverflows(left, right, out result),
            _ => DivideOverflows(left, right, out result),
        };
        if (overflowed)
        {
            return ApplyToReals(arithmeticOperator, left, right);
        }

        return arithmeticOperator == SqlBinaryOperator.Divide && right == 0 ? SqlValue.Null : SqlValue.FromInteger(result);
    }

    private static SqlValue ApplyToReals(SqlBinaryOperator arithmeticOperator, double left, double right) => arithmeticOperator switch
    {
        SqlBinaryOperator.Add => SqlValue.FromReal(left + right),
        SqlBinaryOperator.Subtract => SqlValue.FromReal(left - right),
        SqlBinaryOperator.Multiply => SqlValue.FromReal(left * right),
        _ => right == 0 ? SqlValue.Null : SqlValue.FromReal(left / right),
    };

    private static SqlValue Remainder(SqlValue left, SqlValue right)
    {
        long dividend = SqlCast.ToInteger(left).Integer;
        long divisor = SqlCast.ToInteger(right).Integer;
        if (divisor == 0)
        {
            return SqlValue.Null;
        }

        // x % -1 is 0 for every x; computing long.MinValue % -1 would overflow.
        long remainder = divisor == -1 ? 0 : dividend % divisor;
        return left.StorageClass == SqlStorageClass.Real || right.StorageClass == SqlStorageClass.Real
            ? SqlValue.FromReal(remainder)
            : SqlValue.FromInteger(remainder);
    }

    private static bool AddOverflows(long left, long right, out long sum)
    {
        sum = unchecked(left + right);
        return ((left ^ sum) & (right ^ sum)) < 0;
    }

    private static bool SubtractOverflows(long left, long right, out long difference)
    {
        difference = unchecked(left - right);
        return ((left ^ right) & (left ^ difference)) < 0;
    }

    private static bool MultiplyOverflows(long left, long right, out long product)
    {
        long high = Math.BigMul(left, right, out product);
        return high != product >> 63;
    }

    private static bool DivideOverflows(long left, long right, out long quotient)
    {
        bool overflows = left == long.MinValue && right == -1;
        quotient = overflows || right == 0 ? 0 : left / right;
        return overflows;
    }

    private static double AsReal(SqlValue number) =>
        number.StorageClass == SqlStorageClass.Integer ? number.Integer : number.Real;
}
