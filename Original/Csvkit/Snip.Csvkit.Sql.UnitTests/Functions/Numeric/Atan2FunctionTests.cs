namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>atan2(Y,X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class Atan2FunctionTests
{
    [TestMethod]
    [DataRow("atan2", "1; 1", "real:0.785398163397448", DisplayName = "atan2: observed, the arctangent of Y/X")]
    [DataRow("atan2", "0; -1", "real:3.14159265358979", DisplayName = "atan2: observed, the quadrant follows the signs")]
    [DataRow("atan2", "-0.0; -1", "real:-3.14159265358979", DisplayName = "atan2: observed, negative zero Y")]
    [DataRow("atan2", "NULL; 1", "null", DisplayName = "atan2: lang_mathfunc, NULL Y")]
    [DataRow("atan2", "1; NULL", "null", DisplayName = "atan2: lang_mathfunc, NULL X")]
    [DataRow("atan2", "'1'; '1'", "real:0.785398163397448", DisplayName = "atan2: lang_mathfunc, strings that look like numbers")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
