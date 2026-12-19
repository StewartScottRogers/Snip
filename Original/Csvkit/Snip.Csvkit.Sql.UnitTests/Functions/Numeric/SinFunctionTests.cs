namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>sin(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class SinFunctionTests
{
    [TestMethod]
    [DataRow("sin", "0", "real:0.0", DisplayName = "sin: lang_mathfunc, the sine")]
    [DataRow("sin", "1.5707963267948966", "real:1.0", DisplayName = "sin: observed, sin of a right angle")]
    [DataRow("sin", "NULL", "null", DisplayName = "sin: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
