namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>ln(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class LnFunctionTests
{
    [TestMethod]
    [DataRow("ln", "1", "real:0.0", DisplayName = "ln: lang_mathfunc, the natural logarithm")]
    [DataRow("ln", "2.718281828459045", "real:1.0", DisplayName = "ln: lang_mathfunc, ln(e)")]
    [DataRow("ln", "'2.718281828459045'", "real:1.0", DisplayName = "ln: lang_mathfunc, text that looks like a number")]
    [DataRow("ln", "0", "null", DisplayName = "ln: observed, NULL at 0, not -Inf")]
    [DataRow("ln", "-1", "null", DisplayName = "ln: observed, NULL below 0")]
    [DataRow("ln", "1e999", "real:Inf", DisplayName = "ln: observed, infinity")]
    [DataRow("ln", "NULL", "null", DisplayName = "ln: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
