namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>quote(X)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class QuoteFunctionTests
{
    [TestMethod]
    [DataRow("quote('it''s')", "text:'it''s'", DisplayName = "lang_corefunc: a string in quotes, quotes doubled")]
    [DataRow("quote('')", "text:''", DisplayName = "lang_corefunc: an empty string")]
    [DataRow("quote('a' || char(0) || 'b')", "text:'a'", DisplayName = "lang_corefunc: truncated before the first NUL")]
    [DataRow("quote(x'00ff')", "text:X'00FF'", DisplayName = "lang_corefunc: a BLOB as a hexadecimal literal")]
    [DataRow("quote(x'')", "text:X''", DisplayName = "observed: an empty BLOB")]
    [DataRow("quote(NULL)", "text:NULL", DisplayName = "lang_corefunc: NULL")]
    [DataRow("quote(12)", "text:12", DisplayName = "observed: an INTEGER")]
    [DataRow("quote(1.5)", "text:1.5", DisplayName = "observed: a REAL that reads back")]
    [DataRow("quote(0.1)", "text:0.1", DisplayName = "observed: 15 digits read back")]
    [DataRow("quote(100.0)", "text:100.0", DisplayName = "observed: a whole REAL")]
    [DataRow("quote(1e100)", "text:1.0e+100", DisplayName = "observed: exponent form")]
    [DataRow("quote(1e-5)", "text:1.0e-05", DisplayName = "observed: a small REAL")]
    [DataRow("quote(-0.0)", "text:0.0", DisplayName = "observed: negative zero")]
    [DataRow("quote(5e-324)", "text:4.94065645841247e-324", DisplayName = "observed: the least REAL")]
    [DataRow("quote(1e16+2)", "text:1.0000000000000002e+16", DisplayName = "observed: every digit when 15 do not read back")]
    [DataRow("quote(123456789012345678.0)", "text:1.2345678901234568e+17", DisplayName = "observed: trailing zeros dropped")]
    [DataRow("quote(1/3.0)", "text:3.333333333333333148e-01", DisplayName = "observed: 19 digits")]
    [DataRow("quote(-2/3.0)", "text:-6.666666666666666296e-01", DisplayName = "observed: a negative REAL")]
    [DataRow("quote(1e999)", "text:9.0e+999", DisplayName = "observed: infinity")]
    [DataRow("quote(-1e999)", "text:-9.0e+999", DisplayName = "observed: negative infinity")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("quote()", "wrong number of arguments to function quote()")]
    [DataRow("quote(1, 2)", "wrong number of arguments to function quote()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
