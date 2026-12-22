namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's tangent in every octant, below and above the Payne-Hanek threshold (2**29). Every expected value was
/// measured with mlr 6.24.0: <c>mlr -n put 'end{print tan(1)}'</c>, with <c>1/0</c> for infinity and <c>sqrt(-1)</c> for NaN.
/// </summary>
[TestClass]
public sealed class GoTangentTests
{
    [TestMethod]
    [DataRow("tan", "0", "float 0")]
    [DataRow("tan", "-0.0", "float -0")]
    [DataRow("tan", "Infinity", "float NaN")]
    [DataRow("tan", "-Infinity", "float NaN")]
    [DataRow("tan", "NaN", "float NaN")]
    [DataRow("tan", "0.5", "float 0.5463024898437905")]
    [DataRow("tan", "-0.5", "float -0.5463024898437905")]
    [DataRow("tan", "1", "float 1.557407724654902")]
    [DataRow("tan", "-1", "float -1.557407724654902")]
    [DataRow("tan", "2", "float -2.185039863261519")]
    [DataRow("tan", "3", "float -0.1425465430742778")]
    [DataRow("tan", "4", "float 1.1578212823495775")]
    [DataRow("tan", "5", "float -3.3805150062465854")]
    [DataRow("tan", "6", "float -0.29100619138474915")]
    [DataRow("tan", "7", "float 0.8714479827243188")]
    [DataRow("tan", "-4", "float -1.1578212823495775")]
    [DataRow("tan", "100.7", "float 0.17066363924961303")]
    [DataRow("tan", "1e-8", "float 0.00000001")]
    [DataRow("tan", "536870911", "float -4.119771864188235")]
    [DataRow("tan", "536870912", "float -0.3455106923343039")]
    [DataRow("tan", "-536870912", "float 0.3455106923343039")]
    [DataRow("tan", "1000000000", "float 0.6514522021451411")]
    [DataRow("tan", "1500000000", "float 1.17597213401217")]
    [DataRow("tan", "2e9", "float 2.2635192929011994")]
    [DataRow("tan", "3e9", "float -6.14228263231394")]
    [DataRow("tan", "4e9", "float -1.0978579069952805")]
    [DataRow("tan", "5e9", "float -0.2602642240172685")]
    [DataRow("tan", "6e9", "float 0.33447742964707833")]
    [DataRow("tan", "40000000000000000", "float -0.4647802359791347")]
    [DataRow("tan", "1e22", "float -1.6287782256068992")]
    [DataRow("tan", "-1e22", "float 1.6287782256068992")]
    [DataRow("tan", "5.319372648326541e255", "float -2064602350816030000")]
    [DataRow("tan", "1.7976931348623157e308", "float -0.004962015874444917")]
    public void Call_BranchArguments_GivesMillersAnswer(string name, string argument, string expected)
    {
        string actual = MathCalls.Evaluate(name, argument);

        Assert.AreEqual(expected, actual);
    }
}
