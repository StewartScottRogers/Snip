namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>pow(X,Y)</c> and <c>power(X,Y)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class PowFunctionTests
{
    [TestMethod]
    [DataRow("pow", "2; 10", "real:1024.0", DisplayName = "pow: lang_mathfunc, X raised to the power Y, as a REAL")]
    [DataRow("power", "2; 0.5", "real:1.4142135623731", DisplayName = "power: lang_mathfunc, power is pow")]
    [DataRow("pow", "0; -1", "real:Inf", DisplayName = "pow: observed, zero to a negative power")]
    [DataRow("pow", "-8; 0.333333333333333", "null", DisplayName = "pow: observed, NULL for a negative X to a fractional power")]
    [DataRow("pow", "0; 0", "real:1.0", DisplayName = "pow: observed, zero to the zero")]
    [DataRow("pow", "-1; 1e999", "real:1.0", DisplayName = "pow: observed, -1 to an infinite power")]
    [DataRow("pow", "2; 1024", "real:Inf", DisplayName = "pow: observed, overflow is infinity")]
    [DataRow("pow", "'2'; '3'", "real:8.0", DisplayName = "pow: lang_mathfunc, strings that look like numbers")]
    [DataRow("pow", "2; NULL", "null", DisplayName = "pow: lang_mathfunc, NULL Y")]
    [DataRow("pow", "NULL; 2", "null", DisplayName = "pow: lang_mathfunc, NULL X")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
