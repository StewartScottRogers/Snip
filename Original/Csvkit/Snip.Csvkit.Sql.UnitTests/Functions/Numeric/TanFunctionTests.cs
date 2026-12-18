namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>tan(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class TanFunctionTests
{
    [TestMethod]
    [DataRow("tan", "0", "real:0.0", DisplayName = "tan: lang_mathfunc, the tangent")]
    [DataRow("tan", "0.7853981633974483", "real:1.0", DisplayName = "tan: observed, tan of pi/4")]
    [DataRow("tan", "NULL", "null", DisplayName = "tan: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
