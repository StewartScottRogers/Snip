namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>floor(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class FloorFunctionTests
{
    [TestMethod]
    [DataRow("floor", "1.7", "real:1.0", DisplayName = "floor: lang_mathfunc, a positive X rounds toward zero")]
    [DataRow("floor", "-1.2", "real:-2.0", DisplayName = "floor: lang_mathfunc, a negative X rounds away from zero")]
    [DataRow("floor", "5", "integer:5", DisplayName = "floor: observed, an INTEGER stays INTEGER")]
    [DataRow("floor", "'-1.5'", "real:-2.0", DisplayName = "floor: lang_mathfunc, text that looks like a number")]
    [DataRow("floor", "1e999", "real:Inf", DisplayName = "floor: observed, infinity")]
    [DataRow("floor", "-0.5", "real:-1.0", DisplayName = "floor: observed, a negative fraction")]
    [DataRow("floor", "NULL", "null", DisplayName = "floor: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
