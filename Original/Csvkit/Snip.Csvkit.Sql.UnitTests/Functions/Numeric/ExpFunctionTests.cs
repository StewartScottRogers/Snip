namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>exp(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class ExpFunctionTests
{
    [TestMethod]
    [DataRow("exp", "1", "real:2.71828182845905", DisplayName = "exp: lang_mathfunc, e is approximately 2.71828182845905")]
    [DataRow("exp", "0", "real:1.0", DisplayName = "exp: observed, e to the 0")]
    [DataRow("exp", "1000", "real:Inf", DisplayName = "exp: observed, overflow is infinity")]
    [DataRow("exp", "-1000", "real:0.0", DisplayName = "exp: observed, underflow is 0")]
    [DataRow("exp", "NULL", "null", DisplayName = "exp: lang_mathfunc, NULL")]
    [DataRow("exp", "'x'", "null", DisplayName = "exp: lang_mathfunc, text that is not a number")]
    [DataRow("exp", "'1abc'", "null", DisplayName = "exp: observed, text with trailing characters")]
    [DataRow("exp", "''", "null", DisplayName = "exp: observed, empty text")]
    [DataRow("exp", "x'31'", "null", DisplayName = "exp: observed, a blob")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
