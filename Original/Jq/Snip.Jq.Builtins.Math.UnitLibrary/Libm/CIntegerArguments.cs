namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// The C math functions jq calls with a double where C takes an integer, which C converts as
/// <see cref="CIntegerConversion"/> does: <c>ldexp</c> and <c>scalbln</c> (the power of two), <c>jn</c> and <c>yn</c>
/// (the order).
/// </summary>
internal static class CIntegerArguments
{
    /// <summary>C's <c>ldexp</c>: x times 2 to the power of y as a C <c>int</c>.</summary>
    /// <param name="x">The double.</param>
    /// <param name="y">The power of two.</param>
    /// <returns>The scaled double.</returns>
    public static double Ldexp(double x, double y) => double.ScaleB(x, CIntegerConversion.ToInt32(y));

    /// <summary>C's <c>scalbln</c>: x times 2 to the power of y as a C <c>long</c>.</summary>
    /// <param name="x">The double.</param>
    /// <param name="y">The power of two.</param>
    /// <param name="longIs64Bits">Whether a C <c>long</c> is 64 bits (Linux, macOS) rather than 32 (Windows).</param>
    /// <returns>The scaled double.</returns>
    public static double Scalbln(double x, double y, bool longIs64Bits)
    {
        long power = longIs64Bits ? CIntegerConversion.ToInt64(y) : CIntegerConversion.ToInt32(y);
        return double.ScaleB(x, (int)long.Clamp(power, int.MinValue, int.MaxValue));
    }

    /// <summary>C's <c>jn</c>: the Bessel function of the first kind of order x as a C <c>int</c>, at y.</summary>
    /// <param name="x">The order.</param>
    /// <param name="y">The argument.</param>
    /// <returns>jn(x, y).</returns>
    public static double Jn(double x, double y) => CMathLibrary.Current.Jn(CIntegerConversion.ToInt32(x), y);

    /// <summary>C's <c>yn</c>: the Bessel function of the second kind of order x as a C <c>int</c>, at y.</summary>
    /// <param name="x">The order.</param>
    /// <param name="y">The argument.</param>
    /// <returns>yn(x, y).</returns>
    public static double Yn(double x, double y) => CMathLibrary.Current.Yn(CIntegerConversion.ToInt32(x), y);
}
