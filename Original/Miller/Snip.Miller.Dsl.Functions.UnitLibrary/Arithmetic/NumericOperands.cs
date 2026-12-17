namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>Builds Miller's numeric operations from their int and float halves.</summary>
internal static class NumericOperands
{
    /// <summary>
    /// Makes an operation that calls <paramref name="ints"/> when both operands are ints, and otherwise
    /// <paramref name="floats"/> on both operands as floats, giving a float, as Miller's <c>_f_if</c>,
    /// <c>_f_fi</c> and <c>_f_ff</c> functions do.
    /// </summary>
    /// <param name="ints">The int-by-int operation.</param>
    /// <param name="floats">The operation on floats.</param>
    /// <returns>The operation on two numbers.</returns>
    public static BinaryOperation IntsOrFloats(IntOperation ints, FloatOperation floats) =>
        (left, right) => left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int
            ? ints(left.IntValue, right.IntValue)
            : MillerValue.FromFloat(floats(ToDouble(left), ToDouble(right)));

    /// <summary>Makes an operation on two int values that gives an int.</summary>
    /// <param name="ints">The int-by-int operation.</param>
    /// <returns>The operation on two int values.</returns>
    public static BinaryOperation Ints(IntOnlyOperation ints) =>
        (left, right) => MillerValue.FromInt(ints(left.IntValue, right.IntValue));

    /// <summary>Negates a number as Miller's unary minus does: the most negative int overflows to float.</summary>
    /// <param name="number">An int or a float.</param>
    /// <returns>The negated number.</returns>
    public static MillerValue Negate(MillerValue number)
    {
        if (number.Kind == MillerValueKind.Float)
        {
            return MillerValue.FromFloat(-number.FloatValue);
        }

        long value = number.IntValue;
        return value == long.MinValue ? MillerValue.FromFloat(-(double)value) : MillerValue.FromInt(-value);
    }

    /// <summary>Gives a number unchanged, as Miller's unary plus does.</summary>
    /// <param name="number">An int or a float.</param>
    /// <returns><paramref name="number"/>.</returns>
    public static MillerValue Identity(MillerValue number) => number;

    /// <summary>Gives an int or a float as a float.</summary>
    /// <param name="number">An int or a float.</param>
    /// <returns>The number as a float.</returns>
    public static double ToDouble(MillerValue number) =>
        number.Kind == MillerValueKind.Int ? number.IntValue : number.FloatValue;
}
