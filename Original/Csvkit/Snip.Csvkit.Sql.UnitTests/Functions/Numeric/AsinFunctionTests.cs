namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>asin(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class AsinFunctionTests
{
    [TestMethod]
    [DataRow("asin", "0", "real:0.0", DisplayName = "asin: lang_mathfunc, the arcsine in radians")]
    [DataRow("asin", "1", "real:1.5707963267949", DisplayName = "asin: lang_mathfunc, a right angle")]
    [DataRow("asin", "2", "null", DisplayName = "asin: observed, NULL above 1")]
    [DataRow("asin", "-2", "null", DisplayName = "asin: observed, NULL below -1")]
    [DataRow("asin", "'x'", "null", DisplayName = "asin: lang_mathfunc, text that is not a number")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
