namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>abs(X)</c>, <c>lang_corefunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class AbsFunctionTests
{
    [TestMethod]
    [DataRow("abs", "-5", "integer:5", DisplayName = "abs: lang_corefunc, an INTEGER stays INTEGER")]
    [DataRow("abs", "-5.5", "real:5.5", DisplayName = "abs: lang_corefunc, the absolute value of a REAL")]
    [DataRow("abs", "NULL", "null", DisplayName = "abs: lang_corefunc, NULL if X is NULL")]
    [DataRow("abs", "'abc'", "real:0.0", DisplayName = "abs: lang_corefunc, 0.0 for a string that cannot be converted")]
    [DataRow("abs", "x''", "real:0.0", DisplayName = "abs: lang_corefunc, 0.0 for a blob that cannot be converted")]
    [DataRow("abs", "'-3'", "real:3.0", DisplayName = "abs: observed, integer text is read as a REAL")]
    [DataRow("abs", "'12abc'", "real:12.0", DisplayName = "abs: observed, text is read by its numeric prefix")]
    [DataRow("abs", "' -4 '", "real:4.0", DisplayName = "abs: observed, leading white space is skipped")]
    [DataRow("abs", "x'2D37'", "real:7.0", DisplayName = "abs: observed, a blob is read as its text")]
    [DataRow("abs", "'0x10'", "real:0.0", DisplayName = "abs: observed, hexadecimal text is not read")]
    [DataRow("abs", "'1.e5'", "real:100000.0", DisplayName = "abs: observed, a point with no fraction before the exponent")]
    [DataRow("abs", "'1e'", "real:1.0", DisplayName = "abs: observed, an exponent with no digits is not read")]
    [DataRow("abs", "'1E2x'", "real:100.0", DisplayName = "abs: observed, an upper-case exponent")]
    [DataRow("abs", "'.5x'", "real:0.5", DisplayName = "abs: observed, a fraction alone")]
    [DataRow("abs", "'-'", "real:0.0", DisplayName = "abs: observed, a sign alone")]
    [DataRow("abs", "-0.0", "real:0.0", DisplayName = "abs: observed, negative zero")]
    [DataRow("abs", "-9223372036854775807", "integer:9223372036854775807", DisplayName = "abs: observed, the least INTEGER that has a positive twin")]
    [DataRow("abs", "-1e999", "real:Inf", DisplayName = "abs: observed, infinity")]
    [DataRow("abs", "'-9223372036854775808'", "real:9.22337203685478e+18", DisplayName = "abs: observed, the least integer as TEXT is a REAL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Invoke_LeastInteger_ThrowsIntegerOverflow()
    {
        SqlException error = Assert.ThrowsExactly<SqlException>(() => FunctionCalls.Scalar("abs", "-9223372036854775808"));

        Assert.AreEqual("integer overflow", error.Message, "lang_corefunc: abs(-9223372036854775808) throws an integer overflow error.");
    }
}
