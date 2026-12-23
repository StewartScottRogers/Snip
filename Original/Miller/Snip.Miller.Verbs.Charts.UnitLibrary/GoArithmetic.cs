namespace Snip.Miller.Verbs.Charts;

/// <summary>Reads and converts numbers as these verbs' Go code does.</summary>
internal static class GoArithmetic
{
    /// <summary>2 to the 63rd, the first float past the largest int.</summary>
    private const double PastLargestInt = 9223372036854775808.0;

    /// <summary>Gets an int or a float as a float, as Go's <c>GetNumericToFloatValue</c>.</summary>
    /// <param name="value">The value.</param>
    /// <param name="number">The float, or 0.</param>
    /// <returns>Whether the value is a number.</returns>
    public static bool TryGetNumber(MillerValue value, out double number)
    {
        number = value.Kind switch
        {
            MillerValueKind.Int => value.IntValue,
            MillerValueKind.Float => value.FloatValue,
            _ => 0,
        };
        return value.IsNumeric;
    }

    /// <summary>Converts a float to an int as Go's <c>int(f)</c> on x64: NaN, the infinities and floats out of range give the smallest int.</summary>
    /// <param name="number">The float.</param>
    /// <returns>The int.</returns>
    public static long ToInt(double number) =>
        number is >= -PastLargestInt and < PastLargestInt ? (long)number : long.MinValue;
}
