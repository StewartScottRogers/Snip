namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>mod(X,Y)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class ModFunctionTests
{
    [TestMethod]
    [DataRow("mod", "7; 3", "real:1.0", DisplayName = "mod: lang_mathfunc, the remainder, as a REAL")]
    [DataRow("mod", "-7; 3", "real:-1.0", DisplayName = "mod: observed, the sign of X")]
    [DataRow("mod", "7; -3", "real:1.0", DisplayName = "mod: observed, the sign of Y does not matter")]
    [DataRow("mod", "7.5; 2", "real:1.5", DisplayName = "mod: lang_mathfunc, it works for non-integer arguments")]
    [DataRow("mod", "7; 0", "null", DisplayName = "mod: observed, NULL for an INTEGER zero divisor")]
    [DataRow("mod", "7; 0.0", "null", DisplayName = "mod: observed, NULL for a REAL zero divisor")]
    [DataRow("mod", "1e999; 2", "null", DisplayName = "mod: observed, NULL for an infinite X")]
    [DataRow("mod", "5; 1e999", "real:5.0", DisplayName = "mod: observed, an infinite Y")]
    [DataRow("mod", "'7'; '3'", "real:1.0", DisplayName = "mod: lang_mathfunc, strings that look like numbers")]
    [DataRow("mod", "7; 'x'", "null", DisplayName = "mod: lang_mathfunc, a string that is not a number")]
    [DataRow("mod", "NULL; 2", "null", DisplayName = "mod: lang_mathfunc, NULL X")]
    [DataRow("mod", "2; NULL", "null", DisplayName = "mod: lang_mathfunc, NULL Y")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
