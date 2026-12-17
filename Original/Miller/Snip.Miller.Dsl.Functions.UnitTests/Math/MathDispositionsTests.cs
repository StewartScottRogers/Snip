namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// What every one-argument math function gives for an argument that is not a number. Measured with mlr
/// 6.24.0 for abs, ceil, floor, round, sgn, exp, sqrt, sin, cbrt, erf, expm1, log1p, invqnorm, qnorm and log
/// (<c>mlr -n put 'end{print typeof(f(x)), f(x)}'</c>); the rest share the same <c>mudispo</c> vector in Miller's source.
/// </summary>
[TestClass]
public sealed class MathDispositionsTests
{
    private static readonly string[] UnaryNames =
    [
        "abs", "acos", "acosh", "asin", "asinh", "atan", "atanh", "cbrt", "ceil", "cos", "cosh", "erf", "erfc", "exp",
        "expm1", "floor", "invqnorm", "log", "log10", "log1p", "qnorm", "round", "sgn", "sin", "sinh", "sqrt", "tan", "tanh",
    ];

    [TestMethod]
    [DataRow("absent", "absent ")]
    [DataRow("empty", "empty ")]
    [DataRow("s:abc", "error (error)")]
    [DataRow("true", "error (error)")]
    [DataRow("map", "absent ")]
    [DataRow("array", "absent ")]
    [DataRow("error", "error (error)")]
    public void Call_NotANumber_GivesMillersAnswerForEveryUnaryFunction(string argument, string expected)
    {
        foreach (string name in UnaryNames)
        {
            string actual = MathCalls.Evaluate(name, argument);

            Assert.AreEqual(expected, actual, name);
        }
    }
}
