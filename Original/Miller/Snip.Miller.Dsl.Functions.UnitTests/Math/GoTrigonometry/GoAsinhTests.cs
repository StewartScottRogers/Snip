namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's inverse hyperbolic sine in each of its ranges. Every expected value was
/// measured with mlr 6.24.0: <c>mlr -n put 'end{print asinh(1)}'</c>, with <c>1/0</c> for infinity and <c>sqrt(-1)</c> for NaN.
/// </summary>
[TestClass]
public sealed class GoAsinhTests
{
    [TestMethod]
    [DataRow("asinh", "0", "float 0")]
    [DataRow("asinh", "-0.0", "float -0")]
    [DataRow("asinh", "Infinity", "float +Inf")]
    [DataRow("asinh", "-Infinity", "float -Inf")]
    [DataRow("asinh", "NaN", "float NaN")]
    [DataRow("asinh", "1e-9", "float 0.000000001")]
    [DataRow("asinh", "-1e-9", "float -0.000000001")]
    [DataRow("asinh", "0.5", "float 0.48121182505960347")]
    [DataRow("asinh", "-0.5", "float -0.48121182505960347")]
    [DataRow("asinh", "2", "float 1.4436354751788103")]
    [DataRow("asinh", "2.5", "float 1.6472311463710958")]
    [DataRow("asinh", "-3", "float -1.8184464592320668")]
    [DataRow("asinh", "1e8", "float 19.11382792451231")]
    [DataRow("asinh", "268435456", "float 20.101268236238415")]
    [DataRow("asinh", "1e10", "float 23.7189981105004")]
    [DataRow("asinh", "-1e300", "float -691.4686750787736")]
    public void Call_BranchArguments_GivesMillersAnswer(string name, string argument, string expected)
    {
        string actual = MathCalls.Evaluate(name, argument);

        Assert.AreEqual(expected, actual);
    }
}
