namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>Miller's bit operators and <c>bitcount</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...); print ...}'</c>.</summary>
[TestClass]
public sealed class BitwiseFunctionsTests
{
    [TestMethod]
    [DataRow("&", "5 3", "int 1")]
    [DataRow("|", "5 3", "int 7")]
    [DataRow("^", "5 3", "int 6")]
    [DataRow("&", "absent 3", "int 3")]
    [DataRow("&", "3 absent", "int 3")]
    [DataRow("&", "absent 1.5", "error (error)")]
    [DataRow("&", "1.5 absent", "error (error)")]
    [DataRow("&", "1.5 3", "error (error)")]
    [DataRow("&", "empty 3", "empty ")]
    [DataRow("&", "3 empty", "empty ")]
    [DataRow("|", "map 3", "absent ")]
    [DataRow("^", "s:a 3", "error (error)")]
    [DataRow("<<", "1 3", "int 8")]
    [DataRow("<<", "1 63", "int -9223372036854775808")]
    [DataRow("<<", "1 64", "int 0")]
    [DataRow("<<", "1 -1", "int 0")]
    [DataRow(">>", "-16 2", "int -4")]
    [DataRow(">>", "-16 70", "int -1")]
    [DataRow(">>", "16 70", "int 0")]
    [DataRow(">>", "5 -1", "int 0")]
    [DataRow(">>>", "-16 2", "int 4611686018427387900")]
    [DataRow(">>>", "-16 64", "int 0")]
    [DataRow(">>>", "5 -1", "int 0")]
    [DataRow("~", "5", "int -6")]
    [DataRow("~", "-1", "int 0")]
    [DataRow("~", "empty", "empty ")]
    [DataRow("~", "1.5", "error (error)")]
    [DataRow("~", "absent", "absent ")]
    [DataRow("bitcount", "255", "int 8")]
    [DataRow("bitcount", "-1", "int 64")]
    [DataRow("bitcount", "0", "int 0")]
    [DataRow("bitcount", "1.5", "error (error)")]
    [DataRow("bitcount", "true", "error (error)")]
    [DataRow("bitcount", "empty", "empty ")]
    [DataRow("bitcount", "absent", "absent ")]
    [DataRow("bitcount", "map", "absent ")]
    public void Call_Arguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = ArithmeticCalls.Evaluate(name, arguments);

        Assert.AreEqual(expected, actual);
    }
}
