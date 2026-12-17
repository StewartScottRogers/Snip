using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// CPython 3.14's default <c>decimal</c> context (<c>prec=28</c>, <c>rounding=ROUND_HALF_EVEN</c>,
/// <c>Emax=999999</c>, <c>Emin=-999999</c>, <c>clamp=0</c>, <c>Overflow</c> trapped) and the
/// <c>_pydecimal</c> methods <c>_fix</c>, <c>_fix_nan</c> and <c>_round_half_even</c> that hold a result in it.
/// </summary>
internal static class PythonDecimalContext
{
    /// <summary>The default precision, <c>prec</c>.</summary>
    public const int Precision = 28;

    /// <summary>The largest adjusted exponent, <c>Emax</c>.</summary>
    public const int Emax = 999999;

    /// <summary>The smallest adjusted exponent, <c>Emin</c>.</summary>
    public const int Emin = -999999;

    /// <summary><c>Context.Etiny()</c>: <c>Emin - prec + 1</c>.</summary>
    public const int Etiny = Emin - Precision + 1;

    /// <summary><c>Context.Etop()</c>: <c>Emax - prec + 1</c>.</summary>
    public const int Etop = Emax - Precision + 1;

    /// <summary>Ports <c>Decimal._fix_nan</c>: keeps the last 28 digits of a longer NaN payload.</summary>
    /// <param name="value">A NaN.</param>
    /// <returns>The NaN, its payload cut to fit.</returns>
    public static PythonDecimal FixNaN(PythonDecimal value) =>
        value.Coefficient.Length > Precision
            ? new PythonDecimal(value.IsNegative, value.Coefficient[^Precision..].TrimStart('0'), BigInteger.Zero, value.Kind)
            : value;

    /// <summary>
    /// Ports <c>Decimal._fix</c> for a finite number: rounds the coefficient to 28 digits half to even,
    /// raises a subnormal exponent to <c>Etiny</c>, and raises <c>Overflow</c> past <c>Emax</c>.
    /// </summary>
    /// <param name="value">A finite decimal.</param>
    /// <returns>The decimal held within the context.</returns>
    /// <exception cref="PythonException"><c>decimal.Overflow</c> when the exponent passes <c>Emax</c>.</exception>
    public static PythonDecimal Fix(PythonDecimal value)
    {
        if (value.Coefficient == "0")
        {
            return FixZero(value);
        }

        BigInteger exponentMinimum = value.Coefficient.Length + value.Exponent - Precision;
        if (exponentMinimum > Etop)
        {
            throw Overflow();
        }

        exponentMinimum = BigInteger.Max(exponentMinimum, Etiny);
        return value.Exponent < exponentMinimum ? Round(value, exponentMinimum) : value;
    }

    /// <summary>The <c>if not self:</c> branch of <c>_fix</c>: a zero's exponent is clamped to <c>[Etiny, Emax]</c>.</summary>
    private static PythonDecimal FixZero(PythonDecimal value)
    {
        BigInteger exponent = BigInteger.Min(BigInteger.Max(value.Exponent, Etiny), Emax);
        return exponent == value.Exponent ? value : new PythonDecimal(value.IsNegative, "0", exponent, PythonDecimalKind.Finite);
    }

    /// <summary>The <c>if self._exp &lt; exp_min:</c> branch of <c>_fix</c>.</summary>
    private static PythonDecimal Round(PythonDecimal value, BigInteger exponentMinimum)
    {
        string coefficient = value.Coefficient;
        BigInteger digitsKept = coefficient.Length + value.Exponent - exponentMinimum;
        if (digitsKept.Sign < 0)
        {
            coefficient = "1";
            digitsKept = BigInteger.Zero;
        }

        int digits = (int)digitsKept;
        string rounded = digits == 0 ? "0" : coefficient[..digits];
        if (RoundHalfEven(coefficient, digits) > 0)
        {
            rounded = (BigInteger.Parse(rounded, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);
            if (rounded.Length > Precision)
            {
                rounded = rounded[..^1];
                exponentMinimum++;
            }
        }

        return exponentMinimum > Etop
            ? throw Overflow()
            : new PythonDecimal(value.IsNegative, rounded, exponentMinimum, PythonDecimalKind.Finite);
    }

    /// <summary>
    /// Ports <c>_round_half_even</c> (over <c>_round_half_up</c>): 1 to round up, 0 when the dropped
    /// digits are all zero, -1 to round down.
    /// </summary>
    /// <param name="coefficient">The coefficient's digits.</param>
    /// <param name="precision">How many leading digits are kept; fewer than the coefficient has.</param>
    /// <returns>1, 0 or -1, as <c>_pydecimal</c> returns.</returns>
    public static int RoundHalfEven(string coefficient, int precision)
    {
        string dropped = coefficient[precision..];
        if (IsExactHalfAfterEven(coefficient, precision))
        {
            return -1;
        }

        if ("56789".Contains(dropped[0], StringComparison.Ordinal))
        {
            return 1;
        }

        return IsAllZeros(dropped) ? 0 : -1;
    }

    /// <summary>
    /// The first test of <c>_round_half_even</c>: <c>_exact_half(self._int, prec)</c> and the last kept digit
    /// (none when <paramref name="precision"/> is 0) is even.
    /// </summary>
    private static bool IsExactHalfAfterEven(string coefficient, int precision) =>
        coefficient[precision] == '5'
        && IsAllZeros(coefficient[(precision + 1)..])
        && (precision == 0 || "02468".Contains(coefficient[precision - 1], StringComparison.Ordinal));

    private static bool IsAllZeros(string digits) => digits.All(digit => digit == '0');

    private static PythonException Overflow() => new("decimal.Overflow", "[<class 'decimal.Overflow'>]");
}
