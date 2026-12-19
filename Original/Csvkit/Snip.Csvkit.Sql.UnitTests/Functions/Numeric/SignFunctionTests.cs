namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>sign(X)</c>, <c>lang_corefunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class SignFunctionTests
{
    [TestMethod]
    [DataRow("sign", "-2.5", "integer:-1", DisplayName = "sign: lang_corefunc, -1 for a negative number, as an INTEGER")]
    [DataRow("sign", "0.0", "integer:0", DisplayName = "sign: lang_corefunc, 0 for zero")]
    [DataRow("sign", "3", "integer:1", DisplayName = "sign: lang_corefunc, +1 for a positive number")]
    [DataRow("sign", "0", "integer:0", DisplayName = "sign: lang_corefunc, 0 for the INTEGER zero")]
    [DataRow("sign", "NULL", "null", DisplayName = "sign: lang_corefunc, NULL for NULL")]
    [DataRow("sign", "'abc'", "null", DisplayName = "sign: lang_corefunc, NULL for a string that is not a number")]
    [DataRow("sign", "'12abc'", "null", DisplayName = "sign: observed, NULL for a string with trailing text")]
    [DataRow("sign", "'-3.5'", "integer:-1", DisplayName = "sign: observed, a well-formed string is read")]
    [DataRow("sign", "' 3 '", "integer:1", DisplayName = "sign: observed, white space around a number is allowed")]
    [DataRow("sign", "x'33'", "null", DisplayName = "sign: observed, NULL for every blob")]
    [DataRow("sign", "'0x10'", "null", DisplayName = "sign: observed, NULL for hexadecimal text")]
    [DataRow("sign", "''", "null", DisplayName = "sign: observed, NULL for empty text")]
    [DataRow("sign", "'1e999'", "integer:1", DisplayName = "sign: observed, an infinite string")]
    [DataRow("sign", "-1e999", "integer:-1", DisplayName = "sign: observed, negative infinity")]
    [DataRow("sign", "-0.0", "integer:0", DisplayName = "sign: observed, negative zero")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }
}
