namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>sqrt(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class SqrtFunctionTests
{
    [TestMethod]
    [DataRow("sqrt", "4", "real:2.0", DisplayName = "sqrt: lang_mathfunc, the square root, a REAL even of an INTEGER")]
    [DataRow("sqrt", "2", "real:1.4142135623731", DisplayName = "sqrt: observed, an irrational root")]
    [DataRow("sqrt", "-1", "null", DisplayName = "sqrt: lang_mathfunc, NULL if X is negative")]
    [DataRow("sqrt", "NULL", "null", DisplayName = "sqrt: lang_mathfunc, NULL")]
    [DataRow("sqrt", "'abc'", "null", DisplayName = "sqrt: lang_mathfunc, a string that is not a number")]
    [DataRow("sqrt", "'4'", "real:2.0", DisplayName = "sqrt: lang_mathfunc, a string that looks like a number")]
    [DataRow("sqrt", "' 4 '", "real:2.0", DisplayName = "sqrt: observed, white space around the number")]
    [DataRow("sqrt", "'4abc'", "null", DisplayName = "sqrt: observed, trailing characters")]
    [DataRow("sqrt", "'1e'", "null", DisplayName = "sqrt: observed, an exponent with no digits")]
    [DataRow("sqrt", "x'34'", "null", DisplayName = "sqrt: observed, a blob")]
    [DataRow("sqrt", "''", "null", DisplayName = "sqrt: observed, empty text")]
    [DataRow("sqrt", "-0.0", "real:0.0", DisplayName = "sqrt: observed, negative zero")]
    [DataRow("sqrt", "1e999", "real:Inf", DisplayName = "sqrt: observed, infinity")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
