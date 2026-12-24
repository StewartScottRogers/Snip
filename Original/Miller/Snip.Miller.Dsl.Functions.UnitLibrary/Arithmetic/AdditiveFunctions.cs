namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// Miller's <c>+</c> and <c>-</c> (unary and binary, ints overflowing to float) and the
/// non-overflowing <c>.+</c> and <c>.-</c>, ported from <c>pkg/bifs/arithmetic.go</c>.
/// </summary>
internal static class AdditiveFunctions
{
    /// <summary>Adds <c>+</c>, <c>-</c>, <c>.+</c> and <c>.-</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        FloatOperation add = new(Add);
        FloatOperation subtract = new(Subtract);
        registry.Register("+", SignOrBinary("+", new UnaryOperation(NumericOperands.Identity), ArithmeticDispositions.Plus.ToFunction("+", NumericOperands.IntsOrFloats(new IntOperation(AddInts), add))));
        registry.Register("-", SignOrBinary("-", new UnaryOperation(NumericOperands.Negate), ArithmeticDispositions.Minus.ToFunction("-", NumericOperands.IntsOrFloats(new IntOperation(SubtractInts), subtract))));
        registry.Register(".+", ArithmeticDispositions.Plus.ToFunction(".+", NumericOperands.IntsOrFloats(new IntOperation(AddIntsWrapping), add)));
        registry.Register(".-", ArithmeticDispositions.DotMinus.ToFunction(".-", NumericOperands.IntsOrFloats(new IntOperation(SubtractIntsWrapping), subtract)));
    }

    private static MillerFunction SignOrBinary(string name, UnaryOperation sign, MillerFunction binary)
    {
        MillerFunction unary = ArithmeticDispositions.UnarySign.ToFunction(name, sign);
        return call => call.Arguments.Count == 1 ? unary(call) : binary(call);
    }

    private static double Add(double a, double b) => a + b;

    private static double Subtract(double a, double b) => a - b;

    /// <summary>Miller's <c>plus_n_ii</c>: overflow is a sign change from two like-signed non-zero operands.</summary>
    private static MillerValue AddInts(long a, long b)
    {
        long sum = unchecked(a + b);
        bool overflowed = ((a ^ sum) & (b ^ sum)) < 0 && sum != 0;
        return overflowed ? MillerValue.FromFloat((double)a + b) : MillerValue.FromInt(sum);
    }

    /// <summary>Miller's <c>minus_n_ii</c>: a zero left operand never overflows, so 0 minus the most negative int stays an int.</summary>
    private static MillerValue SubtractInts(long a, long b)
    {
        long difference = unchecked(a - b);
        bool overflowed = ((a ^ b) & (a ^ difference)) < 0 && a != 0;
        return overflowed ? MillerValue.FromFloat((double)a - b) : MillerValue.FromInt(difference);
    }

    private static MillerValue AddIntsWrapping(long a, long b) => MillerValue.FromInt(unchecked(a + b));

    private static MillerValue SubtractIntsWrapping(long a, long b) => MillerValue.FromInt(unchecked(a - b));
}
