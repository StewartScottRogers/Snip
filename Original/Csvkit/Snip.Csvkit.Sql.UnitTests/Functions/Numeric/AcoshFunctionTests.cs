namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>acosh(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class AcoshFunctionTests
{
    [TestMethod]
    [DataRow("acosh", "1", "real:0.0", DisplayName = "acosh: lang_mathfunc, the hyperbolic arccosine")]
    [DataRow("acosh", "0.5", "null", DisplayName = "acosh: observed, NULL below 1")]
    [DataRow("acosh", "NULL", "null", DisplayName = "acosh: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
