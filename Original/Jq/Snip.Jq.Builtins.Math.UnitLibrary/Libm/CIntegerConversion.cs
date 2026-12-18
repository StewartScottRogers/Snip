namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// C's conversion of a double argument to an <c>int</c> or <c>long</c> parameter as x86-64 compiles it
/// (<c>cvttsd2si</c>): the value truncated toward zero, or the type's smallest value when it is not a number or does not
/// fit. jq passes doubles to <c>jn</c>, <c>yn</c>, <c>ldexp</c> and <c>scalbln</c> this way.
/// </summary>
internal static class CIntegerConversion
{
    /// <summary>Converts to a 32-bit <c>int</c>.</summary>
    /// <param name="x">The double.</param>
    /// <returns>The truncated value, or <see cref="int.MinValue"/>.</returns>
    public static int ToInt32(double x)
    {
        double truncated = double.Truncate(x);
        return truncated >= -2147483648.0 && truncated <= 2147483647.0 ? (int)truncated : int.MinValue;
    }

    /// <summary>Converts to a 64-bit <c>long</c>.</summary>
    /// <param name="x">The double.</param>
    /// <returns>The truncated value, or <see cref="long.MinValue"/>.</returns>
    public static long ToInt64(double x)
    {
        double truncated = double.Truncate(x);
        return truncated >= -9223372036854775808.0 && truncated < 9223372036854775808.0 ? (long)truncated : long.MinValue;
    }
}
