namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>cos(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class CosFunctionTests
{
    [TestMethod]
    [DataRow("cos", "0", "real:1.0", DisplayName = "cos: lang_mathfunc, the cosine")]
    [DataRow("cos", "3.141592653589793", "real:-1.0", DisplayName = "cos: observed, cos(pi)")]
    [DataRow("cos", "NULL", "null", DisplayName = "cos: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
