namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Miller's <c>abs</c>, <c>ceil</c>, <c>floor</c>, <c>round</c> and <c>sgn</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...), ...}'</c>.</summary>
[TestClass]
public sealed class IntPreservingFunctionsTests
{
    [TestMethod]
    [DataRow("abs", "-3", "int 3")]
    [DataRow("abs", "-2.5", "float 2.5")]
    [DataRow("abs", "-9223372036854775808", "float 9223372036854776000")]
    [DataRow("abs", "7", "int 7")]
    [DataRow("ceil", "-2.5", "float -2")]
    [DataRow("ceil", "2.1", "float 3")]
    [DataRow("ceil", "4", "int 4")]
    [DataRow("floor", "-2.5", "float -3")]
    [DataRow("floor", "2.9", "float 2")]
    [DataRow("floor", "-4", "int -4")]
    [DataRow("round", "2.5", "float 3")]
    [DataRow("round", "-2.5", "float -3")]
    [DataRow("round", "0.49999999999999994", "float 0")]
    [DataRow("round", "5", "int 5")]
    [DataRow("sgn", "-0.0", "float 0")]
    [DataRow("sgn", "3.5", "float 1")]
    [DataRow("sgn", "-2", "int -1")]
    [DataRow("sgn", "0", "int 0")]
    [DataRow("sgn", "0.0", "float 0")]
    [DataRow("sgn", "NaN", "float NaN")]
    public void Call_Arguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = MathCalls.Evaluate(name, arguments);

        Assert.AreEqual(expected, actual);
    }
}
