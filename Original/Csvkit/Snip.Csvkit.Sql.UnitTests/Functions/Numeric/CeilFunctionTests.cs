namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>ceil(X)</c> and <c>ceiling(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class CeilFunctionTests
{
    [TestMethod]
    [DataRow("ceil", "1.2", "real:2.0", DisplayName = "ceil: lang_mathfunc, the first integer value greater than or equal to X")]
    [DataRow("ceil", "-1.2", "real:-1.0", DisplayName = "ceil: lang_mathfunc, a negative X rounds toward zero")]
    [DataRow("ceil", "5", "integer:5", DisplayName = "ceil: observed, an INTEGER stays INTEGER")]
    [DataRow("ceiling", "1.5", "real:2.0", DisplayName = "ceiling: lang_mathfunc, ceiling is ceil")]
    [DataRow("ceiling", "-7", "integer:-7", DisplayName = "ceiling: observed, ceiling of an INTEGER")]
    [DataRow("ceil", "NULL", "null", DisplayName = "ceil: lang_mathfunc, NULL")]
    [DataRow("ceil", "'abc'", "null", DisplayName = "ceil: lang_mathfunc, text that is not a number")]
    [DataRow("ceil", "'1.5'", "real:2.0", DisplayName = "ceil: lang_mathfunc, text that looks like a real number")]
    [DataRow("ceil", "'2'", "integer:2", DisplayName = "ceil: observed, text that looks like an integer is an INTEGER")]
    [DataRow("ceil", "'1.5x'", "null", DisplayName = "ceil: observed, text with trailing characters")]
    [DataRow("ceil", "x'31'", "null", DisplayName = "ceil: observed, a blob")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
