using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// <c>&amp; | &lt;&lt; &gt;&gt;</c> and prefix <c>~</c> (sqlite.org <c>lang_expr.html</c> section 2) on 64-bit
/// integers: each operand is cast to INTEGER first, so <c>2.9&amp;3</c> is 2 and <c>~'abc'</c> is -1. A negative shift
/// count shifts the other way; a count of 64 or more shifts every bit out, leaving 0, or -1 for a negative value shifted
/// right (observed, sqlite3 3.50.4).
/// </summary>
internal static class SqlBitwise
{
    private const int BitsInInteger = 64;

    /// <summary>Applies a bitwise operator; NULL when either operand is NULL.</summary>
    internal static SqlValue Apply(SqlBinaryOperator bitwiseOperator, SqlValue left, SqlValue right)
    {
        if (left.IsNull || right.IsNull)
        {
            return SqlValue.Null;
        }

        long leftInteger = SqlCast.ToInteger(left).Integer;
        long rightInteger = SqlCast.ToInteger(right).Integer;
        return SqlValue.FromInteger(bitwiseOperator switch
        {
            SqlBinaryOperator.BitwiseAnd => leftInteger & rightInteger,
            SqlBinaryOperator.BitwiseOr => leftInteger | rightInteger,
            SqlBinaryOperator.ShiftLeft => ShiftLeft(leftInteger, rightInteger),
            _ => ShiftLeft(leftInteger, rightInteger == long.MinValue ? long.MaxValue : -rightInteger),
        });
    }

    /// <summary>Prefix <c>~</c>: the bitwise complement; NULL for NULL.</summary>
    internal static SqlValue Complement(SqlValue operand) =>
        operand.IsNull ? SqlValue.Null : SqlValue.FromInteger(~SqlCast.ToInteger(operand).Integer);

    private static long ShiftLeft(long value, long count)
    {
        if (count >= BitsInInteger)
        {
            return 0;
        }

        if (count <= -BitsInInteger)
        {
            return value < 0 ? -1 : 0;
        }

        return count < 0 ? value >> (int)-count : value << (int)count;
    }
}
