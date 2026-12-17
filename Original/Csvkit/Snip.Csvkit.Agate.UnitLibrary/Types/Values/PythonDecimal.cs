using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// Python's <c>decimal.Decimal</c>, ported from CPython 3.14's <c>Lib/_pydecimal.py</c>: a sign, a
/// coefficient of ASCII digits (<c>_int</c>) and an exponent (<c>_exp</c>), or an infinity or a NaN.
/// It keeps the digits and exponent as parsed, so <c>Decimal('1.50')</c> prints <c>1.50</c>.
/// </summary>
public sealed class PythonDecimal
{
    internal PythonDecimal(bool isNegative, string coefficient, BigInteger exponent, PythonDecimalKind kind)
    {
        IsNegative = isNegative;
        Coefficient = coefficient;
        Exponent = exponent;
        Kind = kind;
    }

    /// <summary>Gets a value indicating whether the sign is negative (<c>_sign == 1</c>).</summary>
    public bool IsNegative { get; }

    /// <summary>
    /// Gets the coefficient's ASCII digits with no leading zeroes (<c>_int</c>): <c>0</c> for zero and
    /// for an infinity, and a NaN's diagnostic payload, empty when it has none.
    /// </summary>
    public string Coefficient { get; }

    /// <summary>Gets the exponent of a finite number (<c>_exp</c>); zero for an infinity or a NaN.</summary>
    public BigInteger Exponent { get; }

    /// <summary>Gets whether the value is finite, an infinity or a NaN.</summary>
    public PythonDecimalKind Kind { get; }

    /// <summary>
    /// Ports <c>Decimal.__new__</c> from a string (<c>_pydecimal.py</c>, <c>Decimal.__new__</c> and
    /// <c>_parser</c>): surrounding whitespace is stripped, every underscore removed, and the rest read as
    /// a sign, digits (any Unicode decimal digit), a point, an exponent, <c>Inf</c>, <c>Infinity</c>,
    /// <c>NaN</c> or <c>sNaN</c> with a payload, letters in any case.
    /// </summary>
    /// <param name="value">The text to read.</param>
    /// <returns>The decimal.</returns>
    /// <exception cref="PythonException">
    /// <c>decimal.InvalidOperation</c> (<c>ConversionSyntax</c>) when the text is not a decimal.
    /// </exception>
    public static PythonDecimal Parse(string value) =>
        TryParse(value) ?? throw new PythonException("decimal.InvalidOperation", "[<class 'decimal.ConversionSyntax'>]");

    /// <summary>Reads <paramref name="value"/> as <see cref="Parse"/> does.</summary>
    /// <param name="value">The text to read.</param>
    /// <returns>The decimal, or <see langword="null"/> where <c>_parser</c> finds no match.</returns>
    public static PythonDecimal? TryParse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return PythonDecimalParser.Parse(value);
    }

    /// <summary>
    /// Ports <c>Decimal.__mul__</c> by <c>Decimal('1')</c> or <c>Decimal('-1')</c> in the default
    /// context (28 digits, <c>ROUND_HALF_EVEN</c>, <c>Emax</c> 999999, <c>Emin</c> -999999), as agate's
    /// <c>Number.cast</c> applies its sign: the coefficient is rounded to 28 digits and the exponent held
    /// in range by <c>_fix</c>.
    /// </summary>
    /// <param name="negative">Multiply by <c>-1</c> rather than <c>1</c>.</param>
    /// <returns>The product.</returns>
    /// <exception cref="PythonException">
    /// <c>decimal.InvalidOperation</c> for a signalling NaN, or <c>decimal.Overflow</c> when the product's
    /// exponent passes <c>Emax</c> (both are trapped in the default context).
    /// </exception>
    public PythonDecimal MultiplyBySign(bool negative)
    {
        bool resultNegative = IsNegative ^ negative;
        return Kind switch
        {
            PythonDecimalKind.SignalingNaN => throw new PythonException("decimal.InvalidOperation", "[<class 'decimal.InvalidOperation'>]"),
            PythonDecimalKind.QuietNaN => PythonDecimalContext.FixNaN(this),
            PythonDecimalKind.Infinity => new PythonDecimal(resultNegative, "0", BigInteger.Zero, PythonDecimalKind.Infinity),
            _ => PythonDecimalContext.Fix(new PythonDecimal(resultNegative, Coefficient, Exponent, PythonDecimalKind.Finite)),
        };
    }

    /// <summary>
    /// Ports <c>Decimal.__str__</c> (<c>eng=False</c>, <c>capitals=1</c>): plain digits while the exponent
    /// is at most zero and the point stays within six places, otherwise one digit, a point and <c>E</c>
    /// with a signed exponent.
    /// </summary>
    /// <returns>Python's <c>str()</c> of the decimal.</returns>
    public override string ToString()
    {
        string sign = IsNegative ? "-" : string.Empty;
        return Kind switch
        {
            PythonDecimalKind.Infinity => sign + "Infinity",
            PythonDecimalKind.QuietNaN => sign + "NaN" + Coefficient,
            PythonDecimalKind.SignalingNaN => sign + "sNaN" + Coefficient,
            _ => sign + FormatFinite(),
        };
    }

    private string FormatFinite()
    {
        BigInteger leftDigits = Exponent + Coefficient.Length;
        BigInteger dotPlace = Exponent <= 0 && leftDigits > -6 ? leftDigits : BigInteger.One;
        string mantissa = FormatMantissa((int)dotPlace);
        BigInteger shown = leftDigits - dotPlace;
        return shown.IsZero ? mantissa : mantissa + "E" + (shown.Sign > 0 ? "+" : string.Empty) + shown.ToString(CultureInfo.InvariantCulture);
    }

    private string FormatMantissa(int dotPlace)
    {
        if (dotPlace <= 0)
        {
            return "0." + new string('0', -dotPlace) + Coefficient;
        }

        if (dotPlace >= Coefficient.Length)
        {
            return Coefficient + new string('0', dotPlace - Coefficient.Length);
        }

        return Coefficient[..dotPlace] + "." + Coefficient[dotPlace..];
    }
}
