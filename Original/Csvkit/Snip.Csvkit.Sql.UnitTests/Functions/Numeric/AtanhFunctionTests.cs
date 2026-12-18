namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>atanh(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class AtanhFunctionTests
{
    [TestMethod]
    [DataRow("atanh", "0.5", "real:0.549306144334055", DisplayName = "atanh: observed, the hyperbolic arctangent")]
    [DataRow("atanh", "1", "real:Inf", DisplayName = "atanh: observed, infinity at 1")]
    [DataRow("atanh", "-1", "real:-Inf", DisplayName = "atanh: observed, negative infinity at -1")]
    [DataRow("atanh", "2", "null", DisplayName = "atanh: observed, NULL above 1")]
    [DataRow("atanh", "NULL", "null", DisplayName = "atanh: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
