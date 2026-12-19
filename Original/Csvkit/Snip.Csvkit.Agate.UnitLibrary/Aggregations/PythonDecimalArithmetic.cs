using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>
/// The <c>decimal.Decimal</c> arithmetic agate's aggregations do, ported from CPython 3.14's <c>Lib/_pydecimal.py</c>
/// in the default context (28 digits, <c>ROUND_HALF_EVEN</c>, <c>InvalidOperation</c>, <c>DivisionByZero</c> and
/// <c>Overflow</c> trapped): <c>__add__</c>, <c>__sub__</c>, <c>__pow__</c> by 2, <c>__truediv__</c> by an
/// <c>int</c>, <c>sqrt</c>, <c>normalize</c> and <c>__float__</c>. The operands are values <c>Number.cast</c> gives,
/// so never a signalling NaN.
/// </summary>
public static class PythonDecimalArithmetic
{
    /// <summary><c>Decimal(0)</c>, which Python's <c>sum</c> adds its first value to.</summary>
    public static PythonDecimal Zero { get; } = new(false, "0", BigInteger.Zero, PythonDecimalKind.Finite);

    /// <summary><c>Decimal(n)</c> for an <c>int</c>: exact, exponent 0.</summary>
    /// <param name="value">The integer.</param>
    /// <returns>The decimal.</returns>
    public static PythonDecimal FromInteger(BigInteger value) =>
        new(value.Sign < 0, BigInteger.Abs(value).ToString(CultureInfo.InvariantCulture), BigInteger.Zero, PythonDecimalKind.Finite);

    /// <summary>Gets a value indicating whether the decimal is a NaN (<c>_isnan</c>).</summary>
    /// <param name="value">The decimal.</param>
    /// <returns><see langword="true"/> for a quiet or signalling NaN.</returns>
    public static bool IsNaN(PythonDecimal value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Kind is PythonDecimalKind.QuietNaN or PythonDecimalKind.SignalingNaN;
    }

    /// <summary>
    /// Ports <c>Decimal.__add__</c>: a NaN operand is the result (the left one first, <c>_check_nans</c>); infinities of
    /// opposite signs raise <c>InvalidOperation</c>; otherwise the exact sum (after <c>_normalize</c>) rounded by <c>_fix</c>.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The sum.</returns>
    /// <exception cref="PythonException"><c>decimal.InvalidOperation</c> for <c>-INF + INF</c>, or <c>decimal.Overflow</c>.</exception>
    public static PythonDecimal Add(PythonDecimal left, PythonDecimal right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (IsNaN(left) || IsNaN(right))
        {
            return IsNaN(left) ? left : right;
        }

        if (left.Kind == PythonDecimalKind.Infinity || right.Kind == PythonDecimalKind.Infinity)
        {
            return AddInfinity(left, right);
        }

        return AddFinite(left, right);
    }

    /// <summary>Ports <c>Decimal.__sub__</c>: a NaN operand is the result, otherwise <c>self + other.copy_negate()</c>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The difference.</returns>
    /// <exception cref="PythonException"><c>decimal.InvalidOperation</c> for <c>INF - INF</c>, or <c>decimal.Overflow</c>.</exception>
    public static PythonDecimal Subtract(PythonDecimal left, PythonDecimal right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (IsNaN(left) || IsNaN(right))
        {
            return IsNaN(left) ? left : right;
        }

        return Add(left, new PythonDecimal(!right.IsNegative, right.Coefficient, right.Exponent, right.Kind));
    }

    /// <summary>
    /// Ports <c>Decimal.__pow__(2)</c>: a NaN is the result, an infinity gives positive infinity, a zero gives
    /// <c>Decimal('0')</c> (exponent 0), and a finite value its exact square at twice its exponent, rounded by
    /// <c>_fix</c> (what <c>_power_exact</c> and the correctly rounded inexact path both give for a square).
    /// </summary>
    /// <param name="value">The base.</param>
    /// <returns>The square.</returns>
    /// <exception cref="PythonException"><c>decimal.Overflow</c> past <c>Emax</c>.</exception>
    public static PythonDecimal Square(PythonDecimal value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Kind switch
        {
            PythonDecimalKind.Finite when value.Coefficient == "0" => Zero,
            PythonDecimalKind.Finite => Finite(false, Coefficient(value) * Coefficient(value), value.Exponent * 2),
            PythonDecimalKind.Infinity => new PythonDecimal(false, "0", BigInteger.Zero, PythonDecimalKind.Infinity),
            _ => value,
        };
    }

    /// <summary>
    /// Ports <c>Decimal.__truediv__</c> by an <c>int</c> (<c>Decimal(n)</c>, exponent 0): a NaN is the result, an
    /// infinity keeps its sign, <c>0 / 0</c> raises <c>InvalidOperation</c> and <c>x / 0</c> <c>DivisionByZero</c>; a
    /// zero keeps its exponent; otherwise 29 digits of quotient, the last nudged off 0 or 5 when inexact, or the
    /// trailing zeroes moved into the exponent back toward the ideal one when exact, rounded by <c>_fix</c>.
    /// </summary>
    /// <param name="dividend">The dividend.</param>
    /// <param name="divisor">The divisor, at least 0 (a length), so the quotient keeps the dividend's sign.</param>
    /// <returns>The quotient.</returns>
    /// <exception cref="PythonException"><c>decimal.InvalidOperation</c>, <c>decimal.DivisionByZero</c> or <c>decimal.Overflow</c>.</exception>
    public static PythonDecimal Divide(PythonDecimal dividend, BigInteger divisor)
    {
        ArgumentNullException.ThrowIfNull(dividend);
        if (dividend.Kind != PythonDecimalKind.Finite)
        {
            return dividend;
        }

        bool dividendIsZero = dividend.Coefficient == "0";
        if (divisor.IsZero)
        {
            throw dividendIsZero ? InvalidOperation() : new PythonException("decimal.DivisionByZero", "[<class 'decimal.DivisionByZero'>]");
        }

        return dividendIsZero
            ? PythonDecimalContext.Fix(new PythonDecimal(dividend.IsNegative, "0", dividend.Exponent, PythonDecimalKind.Finite))
            : DivideFinite(dividend, divisor);
    }

    /// <summary>
    /// Ports <c>Decimal.sqrt</c>: a NaN or positive infinity is the result; a zero gives zero at half its exponent
    /// (rounded down); a negative value raises <c>InvalidOperation</c>; otherwise 29 digits of root by Newton's method,
    /// the last nudged off 0 or 5 when inexact, or the ideal exponent when exact, rounded half to even by <c>_fix</c>.
    /// </summary>
    /// <param name="value">The radicand.</param>
    /// <returns>The square root.</returns>
    /// <exception cref="PythonException"><c>decimal.InvalidOperation</c> for a negative value.</exception>
    public static PythonDecimal Sqrt(PythonDecimal value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (IsOwnSquareRoot(value))
        {
            return value;
        }

        if (IsFiniteZero(value))
        {
            return PythonDecimalContext.Fix(new PythonDecimal(value.IsNegative, "0", FloorHalf(value.Exponent), PythonDecimalKind.Finite));
        }

        return value.IsNegative ? throw InvalidOperation() : SqrtPositive(value);
    }

    /// <summary>
    /// Ports <c>Decimal.normalize</c> for a finite value already within the context: a zero is <c>0</c> (exponent 0),
    /// otherwise its trailing zeroes are moved into the exponent (the <c>Emax</c> bound never stops it: a nonzero value
    /// <c>_fix</c> accepts with a trailing zero has an exponent below <c>Emax</c>).
    /// </summary>
    /// <param name="value">A finite decimal.</param>
    /// <returns>The coefficient's digits and the exponent, as <c>as_tuple()</c> gives them.</returns>
    public static (string Digits, BigInteger Exponent) Normalize(PythonDecimal value)
    {
        ArgumentNullException.ThrowIfNull(value);
        PythonDecimal fixedValue = PythonDecimalContext.Fix(value);
        if (fixedValue.Coefficient == "0")
        {
            return ("0", BigInteger.Zero);
        }

        string digits = fixedValue.Coefficient.TrimEnd('0');
        return (digits, fixedValue.Exponent + fixedValue.Coefficient.Length - digits.Length);
    }

    /// <summary>Ports <c>Decimal.__float__</c>: a quiet NaN is <c>nan</c>; any other value is <c>float(str(self))</c>.</summary>
    /// <param name="value">The decimal, never a signalling NaN.</param>
    /// <returns>The float.</returns>
    public static double ToFloat(PythonDecimal value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return IsNaN(value) ? double.NaN : PythonFloat.Parse(value.ToString());
    }

    /// <summary>The infinite branch of <c>__add__</c>.</summary>
    private static PythonDecimal AddInfinity(PythonDecimal left, PythonDecimal right)
    {
        if (left.Kind == PythonDecimalKind.Infinity)
        {
            return right.Kind == PythonDecimalKind.Infinity && left.IsNegative != right.IsNegative ? throw InvalidOperation() : left;
        }

        return right;
    }

    /// <summary>The finite branch of <c>__add__</c>, with <c>ROUND_HALF_EVEN</c> (so a zero sum is positive unless both are negative zeroes).</summary>
    private static PythonDecimal AddFinite(PythonDecimal left, PythonDecimal right)
    {
        if (left.Coefficient == "0" || right.Coefficient == "0")
        {
            return AddZero(left, right);
        }

        (BigInteger leftCoefficient, BigInteger rightCoefficient, BigInteger commonExponent) = NormalizeOperands(left, right);
        BigInteger sum = (left.IsNegative ? -leftCoefficient : leftCoefficient) + (right.IsNegative ? -rightCoefficient : rightCoefficient);
        return sum.IsZero
            ? PythonDecimalContext.Fix(new PythonDecimal(false, "0", BigInteger.Min(left.Exponent, right.Exponent), PythonDecimalKind.Finite))
            : Finite(sum.Sign < 0, BigInteger.Abs(sum), commonExponent);
    }

    /// <summary>The branch of <c>__add__</c> where either operand is a zero.</summary>
    private static PythonDecimal AddZero(PythonDecimal left, PythonDecimal right)
    {
        BigInteger exponent = BigInteger.Min(left.Exponent, right.Exponent);
        bool leftIsZero = left.Coefficient == "0";
        if (leftIsZero && right.Coefficient == "0")
        {
            return PythonDecimalContext.Fix(new PythonDecimal(left.IsNegative && right.IsNegative, "0", exponent, PythonDecimalKind.Finite));
        }

        PythonDecimal nonzero = leftIsZero ? right : left;
        BigInteger rescaled = BigInteger.Max(exponent, nonzero.Exponent - PythonDecimalContext.Precision - 1);
        return Finite(nonzero.IsNegative, Coefficient(nonzero) * BigInteger.Pow(10, (int)(nonzero.Exponent - rescaled)), rescaled);
    }

    /// <summary>Whether <c>sqrt</c> returns the value itself: a NaN or positive infinity.</summary>
    private static bool IsOwnSquareRoot(PythonDecimal value) => IsNaN(value) || (value.Kind == PythonDecimalKind.Infinity && !value.IsNegative);

    private static bool IsFiniteZero(PythonDecimal value) => value.Kind == PythonDecimalKind.Finite && value.Coefficient == "0";

    /// <summary>
    /// Ports <c>_normalize(op1, op2, prec)</c>: the operand with the smaller exponent, when it lies wholly below the
    /// digits that can matter, is replaced by 1 at a lower exponent; then both are brought to the smaller exponent.
    /// </summary>
    private static (BigInteger Left, BigInteger Right, BigInteger Exponent) NormalizeOperands(PythonDecimal left, PythonDecimal right)
    {
        bool leftIsLarger = left.Exponent >= right.Exponent;
        PythonDecimal larger = leftIsLarger ? left : right;
        PythonDecimal smaller = leftIsLarger ? right : left;
        BigInteger limit = larger.Exponent + BigInteger.Min(-1, larger.Coefficient.Length - PythonDecimalContext.Precision - 2);
        BigInteger smallerCoefficient = Coefficient(smaller);
        BigInteger smallerExponent = smaller.Exponent;
        if (smaller.Coefficient.Length + smallerExponent - 1 < limit)
        {
            smallerCoefficient = BigInteger.One;
            smallerExponent = limit;
        }

        BigInteger largerCoefficient = Coefficient(larger) * BigInteger.Pow(10, (int)(larger.Exponent - smallerExponent));
        return leftIsLarger ? (largerCoefficient, smallerCoefficient, smallerExponent) : (smallerCoefficient, largerCoefficient, smallerExponent);
    }

    /// <summary>The finite, nonzero branch of <c>__truediv__</c>.</summary>
    private static PythonDecimal DivideFinite(PythonDecimal dividend, BigInteger divisor)
    {
        BigInteger magnitude = divisor;
        int shift = magnitude.ToString(CultureInfo.InvariantCulture).Length - dividend.Coefficient.Length + PythonDecimalContext.Precision + 1;
        BigInteger exponent = dividend.Exponent - shift;
        BigInteger coefficient = Coefficient(dividend);
        BigInteger quotient = shift >= 0
            ? BigInteger.DivRem(coefficient * BigInteger.Pow(10, shift), magnitude, out BigInteger remainder)
            : BigInteger.DivRem(coefficient, magnitude * BigInteger.Pow(10, -shift), out remainder);
        if (!remainder.IsZero)
        {
            quotient += (quotient % 5).IsZero ? 1 : 0;
        }
        else
        {
            while (exponent < dividend.Exponent && (quotient % 10).IsZero)
            {
                quotient /= 10;
                exponent++;
            }
        }

        return Finite(dividend.IsNegative, quotient, exponent);
    }

    /// <summary>The positive, finite branch of <c>sqrt</c>.</summary>
    private static PythonDecimal SqrtPositive(PythonDecimal value)
    {
        const int precision = PythonDecimalContext.Precision + 1;
        BigInteger exponent = FloorHalf(value.Exponent);
        BigInteger coefficient = Coefficient(value);
        int digitPairs;
        if (value.Exponent.IsEven)
        {
            digitPairs = (value.Coefficient.Length + 1) >> 1;
        }
        else
        {
            coefficient *= 10;
            digitPairs = (value.Coefficient.Length >> 1) + 1;
        }

        int shift = precision - digitPairs;
        bool exact = true;
        if (shift >= 0)
        {
            coefficient *= BigInteger.Pow(100, shift);
        }
        else
        {
            coefficient = BigInteger.DivRem(coefficient, BigInteger.Pow(100, -shift), out BigInteger remainder);
            exact = remainder.IsZero;
        }

        exponent -= shift;
        BigInteger root = IntegerSquareRoot(coefficient, precision);
        return SqrtResult(root, exponent, shift, exact && root * root == coefficient);
    }

    /// <summary>The end of <c>sqrt</c>: an exact root rescaled to the ideal exponent, an inexact one nudged off 0 or 5.</summary>
    private static PythonDecimal SqrtResult(BigInteger root, BigInteger exponent, int shift, bool exact)
    {
        if (exact)
        {
            root = shift >= 0 ? root / BigInteger.Pow(10, shift) : root * BigInteger.Pow(10, -shift);
            exponent += shift;
        }
        else if ((root % 5).IsZero)
        {
            root += 1;
        }

        return Finite(false, root, exponent);
    }

    /// <summary><c>sqrt</c>'s Newton iteration from <c>10**prec</c>: the floor of the square root of <paramref name="value"/>.</summary>
    private static BigInteger IntegerSquareRoot(BigInteger value, int precision)
    {
        BigInteger root = BigInteger.Pow(10, precision);
        while (true)
        {
            BigInteger quotient = value / root;
            if (root <= quotient)
            {
                return root;
            }

            root = (root + quotient) >> 1;
        }
    }

    /// <summary>Python's <c>exp // 2</c> (and <c>exp &gt;&gt; 1</c>): rounded toward negative infinity.</summary>
    private static BigInteger FloorHalf(BigInteger value) => value >> 1;

    private static BigInteger Coefficient(PythonDecimal value) => BigInteger.Parse(value.Coefficient, CultureInfo.InvariantCulture);

    /// <summary><c>_dec_from_triple(sign, str(coefficient), exponent)._fix(context)</c>.</summary>
    private static PythonDecimal Finite(bool negative, BigInteger coefficient, BigInteger exponent) =>
        PythonDecimalContext.Fix(new PythonDecimal(negative, coefficient.ToString(CultureInfo.InvariantCulture), exponent, PythonDecimalKind.Finite));

    private static PythonException InvalidOperation() => new("decimal.InvalidOperation", "[<class 'decimal.InvalidOperation'>]");
}
