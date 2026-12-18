namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>trunc(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class TruncFunctionTests
{
    [TestMethod]
    [DataRow("trunc", "-1.5", "real:-1.0", DisplayName = "trunc: lang_mathfunc, rounds toward zero")]
    [DataRow("trunc", "1.5", "real:1.0", DisplayName = "trunc: lang_mathfunc, the integer part")]
    [DataRow("trunc", "5", "integer:5", DisplayName = "trunc: observed, an INTEGER stays INTEGER")]
    [DataRow("trunc", "-0.5", "real:0.0", DisplayName = "trunc: observed, a negative fraction is zero")]
    [DataRow("trunc", "'7'", "integer:7", DisplayName = "trunc: observed, integer text is an INTEGER")]
    [DataRow("trunc", "NULL", "null", DisplayName = "trunc: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
