using Snip.Miller.Dsl.Functions.ArithmeticFunctions;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Miller's <c>atan2</c> and <c>roundm</c>, ported from <c>pkg/bifs/mathlib.go</c>.</summary>
internal static class BinaryMathFunctions
{
    /// <summary>Adds <c>atan2</c> and <c>roundm</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("atan2", MathDispositions.Atan2.ToFunction("atan2", Atan2));
        registry.Register("roundm", ArithmeticDispositions.Power.ToFunction("roundm", RoundToMultiple));
    }

    private static MillerValue Atan2(MillerValue y, MillerValue x) =>
        MillerValue.FromFloat(GoAtan2.Atan2(NumericOperands.ToDouble(y), NumericOperands.ToDouble(x)));

    private static MillerValue RoundToMultiple(MillerValue x, MillerValue multiple)
    {
        if (x.Kind == MillerValueKind.Int && multiple.Kind == MillerValueKind.Int)
        {
            return RoundIntToMultiple(x.IntValue, multiple.IntValue);
        }

        return MillerValue.FromFloat(RoundFloatToMultiple(NumericOperands.ToDouble(x), NumericOperands.ToDouble(multiple)));
    }

    /// <summary>Miller's <c>mlr_roundm</c>: <c>round(x / m) * m</c>.</summary>
    private static double RoundFloatToMultiple(double x, double multiple) =>
        IntPreservingFunctions.RoundHalfAwayFromZero(x / multiple) * multiple;

    /// <summary>
    /// Miller's <c>roundm_f_ii</c>: in ints, halves away from zero; a zero multiple or the most negative int
    /// goes through floats, and a product that overflows an int is a float.
    /// </summary>
    private static MillerValue RoundIntToMultiple(long x, long multiple)
    {
        if (multiple == 0 || multiple == long.MinValue || x == long.MinValue)
        {
            return MillerValue.FromInt(GoConversions.ToInt64(RoundFloatToMultiple(x, multiple)));
        }

        long quotient = RoundedQuotient(x, multiple);
        return quotient == 0 ? MillerValue.FromInt(0) : Product(quotient, multiple);
    }

    /// <summary>x / m rounded to the nearest int, halves away from zero.</summary>
    private static long RoundedQuotient(long x, long multiple)
    {
        long quotient = x / multiple;
        long remainder = Math.Abs(x % multiple);
        if (remainder < Math.Abs(multiple) - remainder)
        {
            return quotient;
        }

        return (x < 0) != (multiple < 0) ? quotient - 1 : quotient + 1;
    }

    /// <summary>q * m as an int, or as a float when it overflows.</summary>
    private static MillerValue Product(long quotient, long multiple)
    {
        long product = unchecked(quotient * multiple);
        return product / quotient == multiple ? MillerValue.FromInt(product) : MillerValue.FromFloat((double)quotient * multiple);
    }
}
