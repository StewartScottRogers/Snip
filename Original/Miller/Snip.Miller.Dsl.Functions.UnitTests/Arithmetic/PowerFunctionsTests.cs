namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>Miller's <c>**</c> and <c>pow</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...); print ...}'</c>.</summary>
[TestClass]
public sealed class PowerFunctionsTests
{
    [TestMethod]
    [DataRow("**", "2 10", "int 1024")]
    [DataRow("pow", "2 10", "int 1024")]
    [DataRow("**", "2 -1", "float 0.5")]
    [DataRow("**", "1 -1", "int 1")]
    [DataRow("**", "-1 -1", "int -1")]
    [DataRow("**", "0 -1", "float +Inf")]
    [DataRow("**", "2 0.5", "float 1.4142135623730951")]
    [DataRow("**", "2.0 2", "float 4")]
    [DataRow("**", "-8 0.3333333333333333", "float NaN")]
    [DataRow("**", "3 39", "int 4052555153018976267")]
    [DataRow("**", "3 40", "float 12157665459056929000")]
    [DataRow("**", "3 41", "float 36472996377170790000")]
    [DataRow("**", "2 64", "float 18446744073709552000")]
    [DataRow("**", "-2 63", "int -9223372036854775808")]
    [DataRow("**", "-2 64", "float 18446744073709552000")]
    [DataRow("**", "-3 3", "int -27")]
    [DataRow("**", "10 20", "float 100000000000000000000")]
    [DataRow("**", "5 0", "int 1")]
    [DataRow("**", "absent 2", "int 0")]
    [DataRow("**", "absent 2.0", "float 0")]
    [DataRow("**", "2 absent", "int 2")]
    [DataRow("**", "empty 2", "empty ")]
    [DataRow("**", "absent empty", "absent ")]
    [DataRow("**", "empty absent", "absent ")]
    [DataRow("**", "true absent", "absent ")]
    [DataRow("**", "absent true", "absent ")]
    [DataRow("**", "map 2", "error (error)")]
    [DataRow("**", "2 s:a", "error (error)")]
    public void Call_Arguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = ArithmeticCalls.Evaluate(name, arguments);

        Assert.AreEqual(expected, actual);
    }
}
