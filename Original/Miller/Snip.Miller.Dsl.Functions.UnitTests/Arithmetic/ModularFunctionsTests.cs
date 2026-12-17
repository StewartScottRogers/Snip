namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>Miller's <c>madd</c>, <c>msub</c>, <c>mmul</c> and <c>mexp</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...); print ...}'</c>.</summary>
[TestClass]
public sealed class ModularFunctionsTests
{
    [TestMethod]
    [DataRow("madd", "5 3 7", "int 1")]
    [DataRow("madd", "-5 0 7", "int 2")]
    [DataRow("madd", "5 3 -7", "int 1")]
    [DataRow("madd", "-8 0 -7", "int -8")]
    [DataRow("madd", "5 3 -1", "int 0")]
    [DataRow("msub", "5 6 7", "int 6")]
    [DataRow("mmul", "3 4 7", "int 5")]
    [DataRow("mmul", "3000000000 4000000000 7", "int 3")]
    [DataRow("mexp", "2 10 7", "int 2")]
    [DataRow("mexp", "10 1 7", "int 3")]
    [DataRow("mexp", "5 0 1", "int 0")]
    [DataRow("mexp", "3 5 -7", "int 5")]
    [DataRow("mexp", "2 -1 7", "error (error)")]
    [DataRow("mexp", "absent -1 7", "error (error)")]
    [DataRow("mexp", "absent 2 7", "absent ")]
    [DataRow("mexp", "2 1.5 7", "error (error)")]
    [DataRow("mexp", "2 absent 7", "absent ")]
    [DataRow("madd", "5 3 0", "error (error)")]
    [DataRow("madd", "1.5 3 7", "error (error)")]
    [DataRow("madd", "empty 3 7", "error (error)")]
    [DataRow("madd", "5 empty 7", "error (error)")]
    [DataRow("madd", "5 map 7", "error (error)")]
    [DataRow("madd", "true 3 7", "error (error)")]
    [DataRow("madd", "absent 3 7", "absent ")]
    [DataRow("madd", "5 3 absent", "absent ")]
    [DataRow("madd", "5 error 7", "error (error)")]
    public void Call_Arguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = ArithmeticCalls.Evaluate(name, arguments);

        Assert.AreEqual(expected, actual);
    }
}
