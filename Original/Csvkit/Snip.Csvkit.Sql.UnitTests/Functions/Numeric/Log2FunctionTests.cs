namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>log2(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class Log2FunctionTests
{
    [TestMethod]
    [DataRow("log2", "8", "real:3.0", DisplayName = "log2: lang_mathfunc, the base-2 logarithm")]
    [DataRow("log2", "0", "null", DisplayName = "log2: observed, NULL at 0")]
    [DataRow("log2", "NULL", "null", DisplayName = "log2: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
