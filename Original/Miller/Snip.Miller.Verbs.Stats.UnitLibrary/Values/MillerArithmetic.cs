using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Miller's binary arithmetic, min and max on values of every type, translated from mlr 6.24.0's
/// disposition matrices (<c>pkg/bifs/arithmetic.go</c>): ints stay ints until they overflow to
/// float, int division is exact or float, empty and absent give way to numbers, and mismatched
/// types give <c>(error)</c>. Each table below is written in Go's row and column order
/// (int, float, boolean, empty, string, array, map, error, null, absent) so it reads against the
/// Go source line by line.
/// </summary>
internal static class MillerArithmetic
{
    private const double LargestDoubleBelowTwoToThe63 = 9223372036854774784.0;

    // Go's type index for each MillerValueKind in its declared order: absent, empty, error, string, int, float, boolean, map, array, null.
    private static readonly int[] GoTypeIndexByKind = [9, 3, 7, 4, 0, 1, 2, 6, 5, 8];

    private static readonly Func<MillerValue, MillerValue, MillerValue> Fst = (a, _) => a;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Snd = (_, b) => b;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Abs = (_, _) => MillerValue.Absent;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Vod = (_, _) => MillerValue.Empty;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Nul = (_, _) => MillerValue.Null;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Err = (_, _) => MillerValue.Error;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Ng2 = (_, b) => Negate(b);
    private static readonly Func<MillerValue, MillerValue, MillerValue> Iz0 = (_, _) => MillerValue.FromInt(0);
    private static readonly Func<MillerValue, MillerValue, MillerValue> Fz0 = (_, _) => MillerValue.FromFloat(0);
    private static readonly Func<MillerValue, MillerValue, MillerValue> Add = AddNumbers;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Sub = SubtractNumbers;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Mul = MultiplyNumbers;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Div = DivideNumbers;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Mn = MinNumbers;
    private static readonly Func<MillerValue, MillerValue, MillerValue> Mx = MaxNumbers;
    private static readonly Func<MillerValue, MillerValue, MillerValue> MnB = (a, b) => a.BooleanValue ? b : a;
    private static readonly Func<MillerValue, MillerValue, MillerValue> MxB = (a, b) => b.BooleanValue ? b : a;
    private static readonly Func<MillerValue, MillerValue, MillerValue> MnS = (a, b) => MillerTextEncoding.CompareBytes(a.OutputText, b.OutputText) < 0 ? a : b;
    private static readonly Func<MillerValue, MillerValue, MillerValue> MxS = (a, b) => MillerTextEncoding.CompareBytes(a.OutputText, b.OutputText) > 0 ? a : b;

    private static readonly Func<MillerValue, MillerValue, MillerValue>[][] PlusTable =
    [
        [Add, Add, Err, Fst, Err, Abs, Abs, Err, Fst, Fst],
        [Add, Add, Err, Fst, Err, Abs, Abs, Err, Fst, Fst],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Snd, Snd, Err, Vod, Err, Abs, Abs, Err, Err, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Snd, Snd, Err, Err, Err, Abs, Abs, Err, Nul, Abs],
        [Snd, Snd, Err, Abs, Err, Abs, Abs, Err, Abs, Abs],
    ];

    private static readonly Func<MillerValue, MillerValue, MillerValue>[][] MinusTable =
    [
        [Sub, Sub, Err, Fst, Err, Abs, Abs, Err, Fst, Fst],
        [Sub, Sub, Err, Fst, Err, Abs, Abs, Err, Fst, Fst],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Ng2, Ng2, Err, Vod, Err, Abs, Abs, Err, Err, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Snd, Snd, Err, Err, Err, Abs, Abs, Err, Nul, Abs],
        [Snd, Snd, Err, Abs, Err, Abs, Abs, Err, Abs, Abs],
    ];

    private static readonly Func<MillerValue, MillerValue, MillerValue>[][] TimesTable =
    [
        [Mul, Mul, Err, Fst, Err, Abs, Abs, Err, Fst, Fst],
        [Mul, Mul, Err, Fst, Err, Abs, Abs, Err, Fst, Fst],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Snd, Snd, Err, Vod, Err, Abs, Abs, Err, Err, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Snd, Snd, Err, Err, Err, Abs, Abs, Err, Nul, Abs],
        [Snd, Snd, Err, Abs, Err, Abs, Abs, Err, Abs, Abs],
    ];

    private static readonly Func<MillerValue, MillerValue, MillerValue>[][] DivideTable =
    [
        [Div, Div, Err, Vod, Err, Abs, Abs, Err, Fst, Fst],
        [Div, Div, Err, Vod, Err, Abs, Abs, Err, Fst, Fst],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Vod, Vod, Err, Vod, Err, Abs, Abs, Err, Err, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Iz0, Fz0, Err, Err, Err, Abs, Abs, Err, Err, Abs],
        [Iz0, Fz0, Err, Abs, Err, Abs, Abs, Err, Abs, Abs],
    ];

    private static readonly Func<MillerValue, MillerValue, MillerValue>[][] MinTable =
    [
        [Mn, Mn, Fst, Fst, Fst, Abs, Abs, Err, Fst, Fst],
        [Mn, Mn, Fst, Fst, Fst, Abs, Abs, Err, Fst, Fst],
        [Snd, Snd, MnB, Fst, Fst, Abs, Abs, Err, Fst, Fst],
        [Snd, Snd, Snd, Vod, Vod, Abs, Abs, Err, Fst, Fst],
        [Snd, Snd, Snd, Vod, MnS, Abs, Abs, Err, Fst, Fst],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Err, Err],
        [Snd, Snd, Snd, Snd, Snd, Abs, Abs, Err, Nul, Nul],
        [Snd, Snd, Snd, Snd, Snd, Abs, Abs, Err, Nul, Abs],
    ];

    private static readonly Func<MillerValue, MillerValue, MillerValue>[][] MaxTable =
    [
        [Mx, Mx, Snd, Snd, Snd, Abs, Abs, Err, Nul, Fst],
        [Mx, Mx, Snd, Snd, Snd, Abs, Abs, Err, Nul, Fst],
        [Fst, Fst, MxB, Snd, Snd, Abs, Abs, Err, Nul, Fst],
        [Fst, Fst, Fst, Vod, Snd, Abs, Abs, Err, Nul, Fst],
        [Fst, Fst, Fst, Fst, MxS, Abs, Abs, Err, Nul, Fst],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Abs, Abs, Abs, Abs, Err, Abs, Abs, Abs, Abs, Abs],
        [Err, Err, Err, Err, Err, Abs, Abs, Err, Nul, Err],
        [Nul, Nul, Nul, Nul, Nul, Abs, Abs, Nul, Nul, Abs],
        [Snd, Snd, Snd, Snd, Snd, Abs, Abs, Err, Abs, Abs],
    ];

    /// <summary>Adds as Miller's <c>+</c> does.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The sum.</returns>
    public static MillerValue Plus(MillerValue left, MillerValue right) => Dispatch(PlusTable, left, right);

    /// <summary>Subtracts as Miller's <c>-</c> does.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The difference.</returns>
    public static MillerValue Minus(MillerValue left, MillerValue right) => Dispatch(MinusTable, left, right);

    /// <summary>Multiplies as Miller's <c>*</c> does.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The product.</returns>
    public static MillerValue Times(MillerValue left, MillerValue right) => Dispatch(TimesTable, left, right);

    /// <summary>Divides as Miller's <c>/</c> does: exact int quotients stay ints.</summary>
    /// <param name="left">The dividend.</param>
    /// <param name="right">The divisor.</param>
    /// <returns>The quotient.</returns>
    public static MillerValue Divide(MillerValue left, MillerValue right) => Dispatch(DivideTable, left, right);

    /// <summary>Gives the lesser value as Miller's <c>min</c>: numbers before booleans before strings, empty losing to numbers.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The minimum.</returns>
    public static MillerValue Min(MillerValue left, MillerValue right) => Dispatch(MinTable, left, right);

    /// <summary>Gives the greater value as Miller's <c>max</c>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The maximum.</returns>
    public static MillerValue Max(MillerValue left, MillerValue right) => Dispatch(MaxTable, left, right);

    /// <summary>Negates a number; the most negative int overflows to float.</summary>
    /// <param name="value">An int or a float.</param>
    /// <returns>The negation.</returns>
    public static MillerValue Negate(MillerValue value)
    {
        if (value.Kind == MillerValueKind.Float)
        {
            return MillerValue.FromFloat(-value.FloatValue);
        }

        long integer = value.IntValue;
        return integer == long.MinValue ? MillerValue.FromFloat(-(double)integer) : MillerValue.FromInt(-integer);
    }

    /// <summary>Gives a number's absolute value, keeping its type (Miller's <c>abs</c>); the most negative int overflows to float.</summary>
    /// <param name="value">An int or a float.</param>
    /// <returns>The absolute value.</returns>
    public static MillerValue AbsoluteValue(MillerValue value)
    {
        if (value.Kind == MillerValueKind.Float)
        {
            return MillerValue.FromFloat(Math.Abs(value.FloatValue));
        }

        return value.IntValue >= 0 ? value : Negate(value);
    }

    /// <summary>Gives an int or a float as a double.</summary>
    /// <param name="value">An int or a float.</param>
    /// <returns>The double.</returns>
    public static double ToDouble(MillerValue value) => value.Kind == MillerValueKind.Int ? value.IntValue : value.FloatValue;

    // Go's matrices also have a row and a column for bytes, every cell an error, so bytes are
    // settled here rather than widening every table.
    private static MillerValue Dispatch(Func<MillerValue, MillerValue, MillerValue>[][] table, MillerValue left, MillerValue right) =>
        left.Kind == MillerValueKind.Bytes || right.Kind == MillerValueKind.Bytes
            ? MillerValue.Error
            : table[GoTypeIndex(left.Kind)][GoTypeIndex(right.Kind)](left, right);

    private static int GoTypeIndex(MillerValueKind kind) => GoTypeIndexByKind[(int)kind];

    private static bool BothInts(MillerValue left, MillerValue right) =>
        left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int;

    private static MillerValue AddNumbers(MillerValue left, MillerValue right)
    {
        if (!BothInts(left, right))
        {
            return MillerValue.FromFloat(ToDouble(left) + ToDouble(right));
        }

        long a = left.IntValue;
        long b = right.IntValue;
        long sum = unchecked(a + b);
        return AdditionOverflowed(a, b, sum) ? MillerValue.FromFloat((double)a + b) : MillerValue.FromInt(sum);
    }

    private static MillerValue SubtractNumbers(MillerValue left, MillerValue right)
    {
        if (!BothInts(left, right))
        {
            return MillerValue.FromFloat(ToDouble(left) - ToDouble(right));
        }

        long a = left.IntValue;
        long b = right.IntValue;
        long difference = unchecked(a - b);
        return SubtractionOverflowed(a, b, difference) ? MillerValue.FromFloat((double)a - b) : MillerValue.FromInt(difference);
    }

    // Go's plus_n_ii test: two positives giving a negative, or two negatives giving a positive (a wrap to exactly 0 is not overflow).
    private static bool AdditionOverflowed(long a, long b, long sum) => Math.Sign(a) != 0 && Math.Sign(b) == Math.Sign(a) && Math.Sign(sum) == -Math.Sign(a);

    // Go's minus_n_ii test: a positive minus a negative giving a negative, or a negative minus a positive giving a positive.
    private static bool SubtractionOverflowed(long a, long b, long difference) => Math.Sign(a) != 0 && Math.Sign(b) == -Math.Sign(a) && Math.Sign(difference) == -Math.Sign(a);

    private static MillerValue MultiplyNumbers(MillerValue left, MillerValue right)
    {
        if (!BothInts(left, right))
        {
            return MillerValue.FromFloat(ToDouble(left) * ToDouble(right));
        }

        long a = left.IntValue;
        long b = right.IntValue;
        double product = (double)a * b;
        return Math.Abs(product) > LargestDoubleBelowTwoToThe63 ? MillerValue.FromFloat(product) : MillerValue.FromInt(unchecked(a * b));
    }

    private static MillerValue DivideNumbers(MillerValue left, MillerValue right)
    {
        if (!BothInts(left, right))
        {
            return MillerValue.FromFloat(ToDouble(left) / ToDouble(right));
        }

        long a = left.IntValue;
        long b = right.IntValue;
        if (b == 0 || (a == long.MinValue && b == -1) || a % b != 0)
        {
            return MillerValue.FromFloat((double)a / b);
        }

        return MillerValue.FromInt(a / b);
    }

    private static MillerValue MinNumbers(MillerValue left, MillerValue right)
    {
        if (BothInts(left, right))
        {
            return left.IntValue < right.IntValue ? left : right;
        }

        return MillerValue.FromFloat(Math.Min(ToDouble(left), ToDouble(right)));
    }

    private static MillerValue MaxNumbers(MillerValue left, MillerValue right)
    {
        if (BothInts(left, right))
        {
            return left.IntValue > right.IntValue ? left : right;
        }

        return MillerValue.FromFloat(Math.Max(ToDouble(left), ToDouble(right)));
    }
}
