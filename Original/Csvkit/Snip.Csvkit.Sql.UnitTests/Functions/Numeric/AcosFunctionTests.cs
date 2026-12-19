namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>acos(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class AcosFunctionTests
{
    [TestMethod]
    [DataRow("acos", "1", "real:0.0", DisplayName = "acos: lang_mathfunc, the arccosine in radians")]
    [DataRow("acos", "0", "real:1.5707963267949", DisplayName = "acos: lang_mathfunc, a right angle")]
    [DataRow("acos", "2", "null", DisplayName = "acos: lang_mathfunc, NULL above 1.0")]
    [DataRow("acos", "-2", "null", DisplayName = "acos: lang_mathfunc, NULL below -1.0")]
    [DataRow("acos", "NULL", "null", DisplayName = "acos: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
