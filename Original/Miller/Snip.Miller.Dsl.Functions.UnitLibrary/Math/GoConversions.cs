namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Go's conversions of a float to an int, as mlr 6.24.0's amd64 build does them.</summary>
internal static class GoConversions
{
    /// <summary>
    /// Go's <c>int64(f)</c> on amd64: truncates toward zero, and gives the most negative int for NaN and
    /// for a value out of an int's range (the x86 <c>CVTTSD2SQ</c> answer), where C# would saturate.
    /// </summary>
    /// <param name="value">The float.</param>
    /// <returns>The int.</returns>
    public static long ToInt64(double value) =>
        value is >= -9223372036854775808.0 and < 9223372036854775808.0 ? (long)value : long.MinValue;
}
