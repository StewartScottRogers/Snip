namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Miller's <c>abs</c>, <c>ceil</c>, <c>floor</c>, <c>round</c> and <c>sgn</c>, which keep an int an int
/// (<c>math_unary_i_i</c> in <c>pkg/bifs/mathlib.go</c>): only <c>abs</c> of the most negative int overflows to float.
/// </summary>
internal static class IntPreservingFunctions
{
    private static readonly (string Name, MillerFunction Function)[] Functions =
    [
        ("abs", Function(AbsoluteInt, Math.Abs)),
        ("ceil", Function(Unchanged, Math.Ceiling)),
        ("floor", Function(Unchanged, Math.Floor)),
        ("round", Function(Unchanged, RoundHalfAwayFromZero)),
        ("sgn", Function(SignOfInt, SignOfFloat)),
    ];

    /// <summary>Adds <c>abs</c>, <c>ceil</c>, <c>floor</c>, <c>round</c> and <c>sgn</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        foreach ((string name, MillerFunction function) in Functions)
        {
            registry.Register(name, function);
        }
    }

    /// <summary>Go's <c>math.Round</c>: the nearest whole number, halves away from zero.</summary>
    /// <param name="x">The float.</param>
    /// <returns>The rounded float.</returns>
    public static double RoundHalfAwayFromZero(double x) => Math.Round(x, MidpointRounding.AwayFromZero);

    private static MillerFunction Function(Func<MillerValue, MillerValue> ints, Func<double, double> floats) =>
        MathDispositions.Unary.ToFunction(new IntOrFloat(ints, floats).Compute);

    private static MillerValue Unchanged(MillerValue number) => number;

    private static MillerValue AbsoluteInt(MillerValue number)
    {
        long value = number.IntValue;
        if (value >= 0)
        {
            return number;
        }

        return value == long.MinValue ? MillerValue.FromFloat(-(double)value) : MillerValue.FromInt(-value);
    }

    private static MillerValue SignOfInt(MillerValue number) => MillerValue.FromInt(Math.Sign(number.IntValue));

    /// <summary>Miller's <c>lib.Sgn</c>: 1, -1 or 0 (also for -0), and NaN for NaN.</summary>
    private static double SignOfFloat(double x) => double.IsNaN(x) ? double.NaN : Math.Sign(x);

    /// <summary>One int-preserving function: its int half and its float half.</summary>
    private sealed class IntOrFloat(Func<MillerValue, MillerValue> ints, Func<double, double> floats)
    {
        /// <summary>Applies the half for <paramref name="number"/>'s type.</summary>
        public MillerValue Compute(MillerValue number) =>
            number.Kind == MillerValueKind.Int ? ints(number) : MillerValue.FromFloat(floats(number.FloatValue));
    }
}
