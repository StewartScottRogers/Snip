namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>log10(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class Log10FunctionTests
{
    [TestMethod]
    [DataRow("log10", "1000", "real:3.0", DisplayName = "log10: lang_mathfunc, the base-10 logarithm")]
    [DataRow("log10", "0", "null", DisplayName = "log10: observed, NULL at 0")]
    [DataRow("log10", "NULL", "null", DisplayName = "log10: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
