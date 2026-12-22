namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's hyperbolic functions in each of their ranges, and past overflow. Every expected value was
/// measured with mlr 6.24.0: <c>mlr -n put 'end{print sinh(1)}'</c>, with <c>1/0</c> for infinity and <c>sqrt(-1)</c> for NaN.
/// </summary>
[TestClass]
public sealed class GoHyperbolicTests
{
    [TestMethod]
    [DataRow("sinh", "0", "float 0")]
    [DataRow("sinh", "-0.0", "float -0")]
    [DataRow("sinh", "Infinity", "float +Inf")]
    [DataRow("sinh", "-Infinity", "float -Inf")]
    [DataRow("sinh", "NaN", "float NaN")]
    [DataRow("sinh", "0.3", "float 0.3045202934471426")]
    [DataRow("sinh", "-0.3", "float -0.3045202934471426")]
    [DataRow("sinh", "0.5", "float 0.5210953054937474")]
    [DataRow("sinh", "0.6", "float 0.6366535821482412")]
    [DataRow("sinh", "-3.7", "float -20.21129041679853")]
    [DataRow("sinh", "21", "float 659407867.2416073")]
    [DataRow("sinh", "21.5", "float 1087179776.7882442")]
    [DataRow("sinh", "-30", "float -5343237290762.23")]
    [DataRow("sinh", "709.7", "float +Inf")]
    [DataRow("sinh", "1000", "float +Inf")]
    [DataRow("cosh", "0", "float 1")]
    [DataRow("cosh", "Infinity", "float +Inf")]
    [DataRow("cosh", "-Infinity", "float +Inf")]
    [DataRow("cosh", "NaN", "float NaN")]
    [DataRow("cosh", "0.3", "float 1.0453385141288605")]
    [DataRow("cosh", "-0.3", "float 1.0453385141288605")]
    [DataRow("cosh", "0.6", "float 1.1854652182422676")]
    [DataRow("cosh", "-3.7", "float 20.23601394326887")]
    [DataRow("cosh", "21", "float 659407867.2416073")]
    [DataRow("cosh", "21.5", "float 1087179776.7882442")]
    [DataRow("cosh", "-30", "float 5343237290762.23")]
    [DataRow("cosh", "709.7", "float +Inf")]
    [DataRow("cosh", "1000", "float +Inf")]
    [DataRow("tanh", "0", "float 0")]
    [DataRow("tanh", "-0.0", "float -0")]
    [DataRow("tanh", "Infinity", "float 1")]
    [DataRow("tanh", "-Infinity", "float -1")]
    [DataRow("tanh", "NaN", "float NaN")]
    [DataRow("tanh", "0.3", "float 0.2913126124515909")]
    [DataRow("tanh", "-0.3", "float -0.2913126124515909")]
    [DataRow("tanh", "0.624", "float 0.5539069192039145")]
    [DataRow("tanh", "0.625", "float 0.5545997223493824")]
    [DataRow("tanh", "-0.625", "float -0.5545997223493824")]
    [DataRow("tanh", "5", "float 0.9999092042625951")]
    [DataRow("tanh", "-10", "float -0.9999999958776927")]
    [DataRow("tanh", "44", "float 1")]
    [DataRow("tanh", "45", "float 1")]
    [DataRow("tanh", "-45", "float -1")]
    public void Call_BranchArguments_GivesMillersAnswer(string name, string argument, string expected)
    {
        string actual = MathCalls.Evaluate(name, argument);

        Assert.AreEqual(expected, actual);
    }
}
