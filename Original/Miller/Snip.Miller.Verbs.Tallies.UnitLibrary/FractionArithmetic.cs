namespace Snip.Miller.Verbs.Tallies;

/// <summary>The DSL operators <c>fraction</c> computes with, so that ints stay ints where the DSL keeps them.</summary>
/// <param name="surroundings">Where the operators come from.</param>
/// <param name="multiplier">What each quotient is multiplied by: 1 for fractions, 100 for percents.</param>
internal sealed class FractionArithmetic(VerbSurroundings surroundings, long multiplier)
{
    private readonly MillerValue multiplier = MillerValue.FromInt(multiplier);
    private readonly VerbBuiltInFunction plus = surroundings.FindFunction("+", 2);
    private readonly VerbBuiltInFunction times = surroundings.FindFunction("*", 2);
    private readonly VerbBuiltInFunction divide = surroundings.FindFunction("/", 2);
    private readonly VerbBuiltInFunction compare = surroundings.FindFunction("<=>", 2);

    /// <summary>Gets the int 0.</summary>
    public static MillerValue Zero { get; } = MillerValue.FromInt(0);

    /// <summary>Adds two numbers.</summary>
    /// <param name="left">The first number.</param>
    /// <param name="right">The second number.</param>
    /// <returns>The sum.</returns>
    public MillerValue Add(MillerValue left, MillerValue right) => this.plus(left, right);

    /// <summary>Tells whether a number compares equal to 0, as NaN does in mlr.</summary>
    /// <param name="number">The number.</param>
    /// <returns>Whether it does.</returns>
    public bool IsZero(MillerValue number) => this.compare(number, Zero).IntValue == 0;

    /// <summary>Gives the numerator's share of a denominator that is not zero, times the multiplier.</summary>
    /// <param name="numerator">The numerator.</param>
    /// <param name="denominator">The denominator.</param>
    /// <returns>The share.</returns>
    public MillerValue Share(MillerValue numerator, MillerValue denominator) => this.times(this.divide(numerator, denominator), this.multiplier);
}
