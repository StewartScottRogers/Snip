using Snip.Miller.Dsl.Functions.ArithmeticFunctions;
using Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Miller's one-argument math-library functions, which give a float for an int or a float argument
/// (<c>math_unary_f_i</c> and <c>math_unary_f_f</c> in <c>pkg/bifs/mathlib.go</c>).
/// </summary>
internal static class LibraryMathFunctions
{
    /// <summary>Go's constant <c>1 / math.Ln10</c>, which <c>math.Log10</c> multiplies <c>math.Log</c> by.</summary>
    private const double InverseLn10 = 0.434294481903251827651128918916605082294397005803666566114;

    private static readonly (string Name, Func<double, double> Function)[] Functions =
    [
        ("acos", GoArcTangent.Acos),
        ("acosh", GoAcosh.Acosh),
        ("asin", GoArcTangent.Asin),
        ("asinh", GoAsinh.Asinh),
        ("atan", GoArcTangent.Atan),
        ("atanh", GoAtanh.Atanh),
        ("cbrt", GoCbrt.Cbrt),
        ("cos", GoSineCosine.Cos),
        ("cosh", GoHyperbolic.Cosh),
        ("erf", GoErrorFunctions.Erf),
        ("erfc", GoErrorFunctions.Erfc),
        ("exp", GoExp.Exp),
        ("expm1", GoExpm1.Expm1),
        ("invqnorm", NormalDistribution.Invqnorm),
        ("log", GoLog.Log),
        ("log10", Log10),
        ("log1p", GoLog1p.Log1p),
        ("qnorm", NormalDistribution.Qnorm),
        ("sin", GoSineCosine.Sin),
        ("sinh", GoHyperbolic.Sinh),
        ("sqrt", Math.Sqrt),
        ("tan", GoTangent.Tan),
        ("tanh", GoHyperbolic.Tanh),
    ];

    /// <summary>Adds every one-argument math-library function to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        foreach ((string name, Func<double, double> function) in Functions)
        {
            registry.Register(name, MathDispositions.Unary.ToFunction(NameInReason(name), number => MillerValue.FromFloat(function(NumericOperands.ToDouble(number)))));
        }
    }

    /// <summary>The function as mlr 6.24.0 names it in the reason of a type error: <c>cbrt</c> is called <c>atan</c>.</summary>
    private static string NameInReason(string name) => name == "cbrt" ? "atan" : name;

    private static double Log10(double x) => GoLog.Log(x) * InverseLn10;
}
