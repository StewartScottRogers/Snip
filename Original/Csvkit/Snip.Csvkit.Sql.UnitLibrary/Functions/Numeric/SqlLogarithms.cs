namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// The logarithms of <c>lang_mathfunc.html</c>. Each is NaN (so the function answers NULL) where SQLite answers NULL:
/// an operand not above 0 (<c>ln(0)</c> is NULL, not <c>-Inf</c>), and for <c>log(B,X)</c> a base not above 1
/// (<c>log(1,8)</c> and <c>log(0.5,8)</c> are NULL). <c>log(B,X)</c> is <c>ln(X)/ln(B)</c>: <c>log(10,1000)</c> is
/// <c>2.9999999999999996</c>. All observed, sqlite3 3.50.4.
/// </summary>
internal static class SqlLogarithms
{
    /// <summary>The natural logarithm.</summary>
    /// <param name="operand">X.</param>
    /// <returns>ln(X), or NaN.</returns>
    internal static double Natural(double operand) => operand > 0 ? Math.Log(operand) : double.NaN;

    /// <summary>The base-10 logarithm.</summary>
    /// <param name="operand">X.</param>
    /// <returns>log10(X), or NaN.</returns>
    internal static double Base10(double operand) => operand > 0 ? Math.Log10(operand) : double.NaN;

    /// <summary>The base-2 logarithm.</summary>
    /// <param name="operand">X.</param>
    /// <returns>log2(X), or NaN.</returns>
    internal static double Base2(double operand) => operand > 0 ? Math.Log2(operand) : double.NaN;

    /// <summary>The base-B logarithm, <c>log(B,X)</c>.</summary>
    /// <param name="logBase">B.</param>
    /// <param name="operand">X.</param>
    /// <returns>ln(X)/ln(B), or NaN.</returns>
    internal static double OfBase(double logBase, double operand) =>
        logBase > 1 ? Natural(operand) / Math.Log(logBase) : double.NaN;
}
