using Snip.Miller.Dsl.Functions.ArithmeticFunctions;
using Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Miller's <c>logifit</c>, ported from <c>BIF_logifit</c> in <c>pkg/bifs/mathlib.go</c>.</summary>
internal static class LogisticFitFunction
{
    /// <summary>Adds <c>logifit</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) => registry.Register("logifit", LogisticFit);

    /// <summary>
    /// <c>1 / (1 + exp(-m*x - b))</c>: the first absent, error or JSON null argument is the answer, and any other
    /// argument that is not a number is a type error, whose
    /// reason names only the first two arguments, as mlr's does.
    /// </summary>
    private static MillerValue LogisticFit(MillerFunctionCall call)
    {
        IReadOnlyList<MillerValue> arguments = call.Arguments;
        MillerValue? notLegit = MathArguments.FirstNotLegit(arguments);
        if (notLegit is not null)
        {
            return notLegit;
        }

        if (!MathArguments.AllNumeric(arguments))
        {
            return MillerError.UnacceptableTypes("logifit", arguments[0], arguments[1]);
        }

        double x = NumericOperands.ToDouble(arguments[0]);
        double m = NumericOperands.ToDouble(arguments[1]);
        double b = NumericOperands.ToDouble(arguments[2]);
        return MillerValue.FromFloat(1.0 / (1.0 + GoExp.Exp((-m * x) - b)));
    }
}
