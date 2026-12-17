namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Miller's <c>atan2</c> and <c>roundm</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...), ...}'</c>.</summary>
[TestClass]
public sealed class BinaryMathFunctionsTests
{
    [TestMethod]
    [DataRow("roundm", "7 3", "int 6")]
    [DataRow("roundm", "-7 3", "int -6")]
    [DataRow("roundm", "7 -3", "int 6")]
    [DataRow("roundm", "8 4", "int 8")]
    [DataRow("roundm", "6 4", "int 8")]
    [DataRow("roundm", "-6 4", "int -8")]
    [DataRow("roundm", "7 0", "int -9223372036854775808")]
    [DataRow("roundm", "1 5", "int 0")]
    [DataRow("roundm", "9223372036854775807 2", "float 9223372036854776000")]
    [DataRow("roundm", "7.3 2", "float 8")]
    [DataRow("roundm", "7 2.5", "float 7.5")]
    [DataRow("roundm", "7.5 0.5", "float 7.5")]
    [DataRow("roundm", "absent 3", "int 0")]
    [DataRow("roundm", "absent 3.0", "float 0")]
    [DataRow("roundm", "3 absent", "int 3")]
    [DataRow("roundm", "empty 3", "empty ")]
    [DataRow("roundm", "3 empty", "empty ")]
    [DataRow("roundm", "s:abc 3", "error (error)")]
    [DataRow("roundm", "true absent", "absent ")]
    [DataRow("roundm", "map 3", "error (error)")]
    [DataRow("atan2", "1 2", "float 0.4636476090008061")]
    [DataRow("atan2", "1.5 -2", "float 2.498091544796509")]
    [DataRow("atan2", "1 2.5", "float 0.3805063771123649")]
    [DataRow("atan2", "-1.0 -1", "float -2.356194490192345")]
    [DataRow("atan2", "absent 2", "int 0")]
    [DataRow("atan2", "absent 2.5", "float 0")]
    [DataRow("atan2", "absent true", "error (error)")]
    [DataRow("atan2", "absent empty", "absent ")]
    [DataRow("atan2", "2 absent", "int 2")]
    [DataRow("atan2", "empty 2", "empty ")]
    [DataRow("atan2", "2 empty", "empty ")]
    [DataRow("atan2", "2 s:abc", "error (error)")]
    [DataRow("atan2", "true 2", "error (error)")]
    [DataRow("atan2", "map 2", "error (error)")]
    public void Call_Arguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = MathCalls.Evaluate(name, arguments);

        Assert.AreEqual(expected, actual);
    }
}
