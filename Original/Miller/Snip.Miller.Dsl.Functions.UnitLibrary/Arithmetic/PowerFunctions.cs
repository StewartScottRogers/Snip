using Snip.Miller.Dsl.Functions.MathFunctions;

namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// Miller's <c>**</c> and <c>pow</c>, ported from <c>pkg/bifs/mathlib.go</c>: an int to a non-negative
/// int power is computed exactly in ints and overflows to float; to a negative power it is an int
/// only when the float result is a whole number.
/// </summary>
internal static class PowerFunctions
{
    /// <summary>Adds <c>**</c> and <c>pow</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        MillerFunction power = ArithmeticDispositions.Power.ToFunction(NumericOperands.IntsOrFloats(new IntOperation(RaiseInts), new FloatOperation(GoPow.Pow)));
        registry.Register("**", power);
        registry.Register("pow", power);
    }

    private static MillerValue RaiseInts(long baseValue, long exponent)
    {
        if (exponent >= 0)
        {
            return TryRaiseExactly(baseValue, exponent, out long exact)
                ? MillerValue.FromInt(exact)
                : MillerValue.FromFloat(GoPow.Pow(baseValue, exponent));
        }

        double result = GoPow.Pow(baseValue, exponent);
        long truncated = (long)result;
        return truncated == result ? MillerValue.FromInt(truncated) : MillerValue.FromFloat(result);
    }

    /// <summary>Miller's <c>int64Pow</c>: false when the power does not fit in an int.</summary>
    private static bool TryRaiseExactly(long baseValue, long exponent, out long result)
    {
        bool negative = baseValue < 0 && exponent % 2 == 1;
        ulong magnitudeOfBase = (ulong)Int128.Abs(baseValue);
        bool fits = TryRaiseMagnitude(magnitudeOfBase, exponent, out ulong magnitude)
            && magnitude <= (negative ? 1UL << 63 : long.MaxValue);
        result = negative ? unchecked((long)(0UL - magnitude)) : unchecked((long)magnitude);
        return fits;
    }

    private static bool TryRaiseMagnitude(ulong baseValue, long exponent, out ulong result)
    {
        result = 1;
        while (exponent > 0)
        {
            if ((exponent & 1) == 1 && !TryMultiply(result, baseValue, out result))
            {
                return false;
            }

            exponent >>= 1;
            if (exponent > 0 && !TryMultiply(baseValue, baseValue, out baseValue))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryMultiply(ulong left, ulong right, out ulong product) => Math.BigMul(left, right, out product) == 0;
}
