namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Miller's <c>min</c> and <c>max</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...), ...}'</c>.</summary>
[TestClass]
public sealed class MinMaxFunctionsTests
{
    [TestMethod]
    [DataRow("min", "1 2 3", "int 1")]
    [DataRow("min", "3 1.5", "float 1.5")]
    [DataRow("min", "1 1.0", "float 1")]
    [DataRow("min", "2 true", "int 2")]
    [DataRow("min", "true s:abc", "bool true")]
    [DataRow("min", "true false_", "bool false")]
    [DataRow("min", "false_ true", "bool false")]
    [DataRow("min", "s:abd s:abc", "string abc")]
    [DataRow("min", "1.5 3", "float 1.5")]
    [DataRow("min", "s:abc s:abd", "string abc")]
    [DataRow("min", "s:abc empty", "empty ")]
    [DataRow("min", "empty 5", "int 5")]
    [DataRow("min", "5 absent", "int 5")]
    [DataRow("min", "absent absent", "absent ")]
    [DataRow("min", "absent", "absent ")]
    [DataRow("min", "empty", "empty ")]
    [DataRow("min", "error 1", "error (error)")]
    [DataRow("min", "1 error", "error (error)")]
    [DataRow("min", "map 1", "int 1")]
    [DataRow("min", "array 5", "int 1")]
    [DataRow("min", "", "empty ")]
    [DataRow("min", "-0.0 0.0", "float -0")]
    [DataRow("max", "1 2 3", "int 3")]
    [DataRow("max", "3 1.5", "float 3")]
    [DataRow("max", "1 1.0", "float 1")]
    [DataRow("max", "2 true", "bool true")]
    [DataRow("max", "true s:abc", "string abc")]
    [DataRow("max", "true false_", "bool true")]
    [DataRow("max", "false_ true", "bool true")]
    [DataRow("max", "s:abd s:abc", "string abd")]
    [DataRow("max", "1.5 3", "float 3")]
    [DataRow("max", "s:abc s:abd", "string abd")]
    [DataRow("max", "s:abc empty", "string abc")]
    [DataRow("max", "empty 5", "empty ")]
    [DataRow("max", "5 absent", "int 5")]
    [DataRow("max", "absent absent", "absent ")]
    [DataRow("max", "absent", "absent ")]
    [DataRow("max", "error 1", "error (error)")]
    [DataRow("max", "1 error", "error (error)")]
    [DataRow("max", "map 1", "empty ")]
    [DataRow("max", "array 5", "int 5")]
    [DataRow("max", "", "empty ")]
    public void Call_Arguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = MathCalls.Evaluate(name, arguments);

        Assert.AreEqual(expected, actual);
    }
}
