namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// Miller's <c>*</c> (ints overflowing to float), <c>/</c> (an int only when exact), <c>//</c> and
/// <c>%</c> (flooring, as in Python), and the non-overflowing <c>.*</c> and <c>./</c>, ported from
/// <c>pkg/bifs/arithmetic.go</c>. An int divided by int zero gives the float infinity or NaN.
/// </summary>
internal static class MultiplicativeFunctions
{
    /// <summary>The largest double below 2**63: an int product past it overflows to float.</summary>
    private const double LargestSafeProduct = 9223372036854774784.0;

    /// <summary>Adds <c>*</c>, <c>/</c>, <c>//</c>, <c>%</c>, <c>.*</c> and <c>./</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        FloatOperation multiply = new(Multiply);
        FloatOperation divide = new(Divide);
        registry.Register("*", ArithmeticDispositions.Plus.ToFunction("*", NumericOperands.IntsOrFloats(new IntOperation(MultiplyInts), multiply)));
        registry.Register("/", ArithmeticDispositions.Divide.ToFunction("/", NumericOperands.IntsOrFloats(new IntOperation(DivideInts), divide)));
        registry.Register("//", ArithmeticDispositions.FloorDivide.ToFunction("//", NumericOperands.IntsOrFloats(new IntOperation(FloorDivideInts), new FloatOperation(FloorDivide))));
        registry.Register("%", ArithmeticDispositions.FloorDivide.ToFunction("%", NumericOperands.IntsOrFloats(new IntOperation(ModulusInts), new FloatOperation(Modulus))));
        registry.Register(".*", ArithmeticDispositions.DotTimes.ToFunction(".*", NumericOperands.IntsOrFloats(new IntOperation(MultiplyIntsWrapping), multiply)));
        registry.Register("./", ArithmeticDispositions.DotDivide.ToFunction("./", NumericOperands.IntsOrFloats(new IntOperation(DotDivideInts), divide)));
    }

    private static double Multiply(double a, double b) => a * b;

    private static double Divide(double a, double b) => a / b;

    private static double FloorDivide(double a, double b) => Math.Floor(a / b);

    private static double Modulus(double a, double b) => a - (b * Math.Floor(a / b));

    private static MillerValue MultiplyInts(long a, long b)
    {
        double product = (double)a * b;
        return Math.Abs(product) > LargestSafeProduct ? MillerValue.FromFloat(product) : MillerValue.FromInt(unchecked(a * b));
    }

    private static MillerValue MultiplyIntsWrapping(long a, long b) => MillerValue.FromInt(unchecked(a * b));

    private static MillerValue DivideInts(long a, long b)
    {
        if (b == 0 || (a == long.MinValue && b == -1))
        {
            return MillerValue.FromFloat((double)a / b);
        }

        return a % b == 0 ? MillerValue.FromInt(a / b) : MillerValue.FromFloat((double)a / b);
    }

    private static MillerValue FloorDivideInts(long a, long b)
    {
        if (b == 0 || (a == long.MinValue && b == -1))
        {
            return MillerValue.FromFloat((double)a / b);
        }

        long quotient = a / b;
        bool roundsTowardZero = a % b != 0 && (a < 0) != (b < 0);
        return MillerValue.FromInt(roundsTowardZero ? quotient - 1 : quotient);
    }

    private static MillerValue ModulusInts(long a, long b)
    {
        if (b == 0)
        {
            return MillerValue.FromFloat((double)a / b);
        }

        // Miller adds the modulus whenever the signs differ, even to a zero remainder: 6 % -3 is -3.
        long remainder = b == -1 ? 0 : a % b;
        bool signsDiffer = (a >= 0) != (b >= 0);
        return MillerValue.FromInt(signsDiffer ? remainder + b : remainder);
    }

    private static MillerValue DotDivideInts(long a, long b)
    {
        if (b == 0)
        {
            return MillerValue.FromFloat((double)a / b);
        }

        return MillerValue.FromInt(b == -1 ? unchecked(-a) : a / b);
    }
}
