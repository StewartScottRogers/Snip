namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>tanh(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class TanhFunctionTests
{
    [TestMethod]
    [DataRow("tanh", "1", "real:0.761594155955765", DisplayName = "tanh: observed, the hyperbolic tangent")]
    [DataRow("tanh", "1000", "real:1.0", DisplayName = "tanh: observed, a large X")]
    [DataRow("tanh", "NULL", "null", DisplayName = "tanh: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
