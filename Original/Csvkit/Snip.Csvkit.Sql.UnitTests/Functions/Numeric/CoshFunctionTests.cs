namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>cosh(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class CoshFunctionTests
{
    [TestMethod]
    [DataRow("cosh", "1", "real:1.54308063481524", DisplayName = "cosh: observed, the hyperbolic cosine")]
    [DataRow("cosh", "1000", "real:Inf", DisplayName = "cosh: observed, overflow is infinity")]
    [DataRow("cosh", "NULL", "null", DisplayName = "cosh: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
