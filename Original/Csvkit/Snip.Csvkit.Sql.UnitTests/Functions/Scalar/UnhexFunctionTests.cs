namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>unhex(X)</c> and <c>unhex(X,Y)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class UnhexFunctionTests
{
    [TestMethod]
    [DataRow("unhex('616263')", "blob:X'616263'", DisplayName = "lang_corefunc: hexadecimal to a BLOB")]
    [DataRow("unhex('AbCd')", "blob:X'ABCD'", DisplayName = "lang_corefunc: either case")]
    [DataRow("unhex('6162 63', ' ')", "blob:X'616263'", DisplayName = "lang_corefunc: Y characters between pairs are ignored")]
    [DataRow("unhex('-61-62-', '-')", "blob:X'6162'", DisplayName = "lang_corefunc: ignored at either end")]
    [DataRow("unhex('6 162', ' ')", "null", DisplayName = "lang_corefunc: not inside a pair")]
    [DataRow("unhex('61626')", "null", DisplayName = "lang_corefunc: an odd digit")]
    [DataRow("unhex('zz')", "null", DisplayName = "lang_corefunc: not hexadecimal")]
    [DataRow("unhex('61 62')", "null", DisplayName = "lang_corefunc: a space not in Y")]
    [DataRow("unhex('61 ', '')", "null", DisplayName = "observed: an empty Y ignores nothing")]
    [DataRow("unhex('aa', 'a')", "blob:X'AA'", DisplayName = "observed: a pair wins over an ignored character")]
    [DataRow("unhex('a', 'a')", "null", DisplayName = "observed: a digit without its pair")]
    [DataRow("unhex('61é62', 'é')", "blob:X'6162'", DisplayName = "observed: Y counts characters")]
    [DataRow("unhex('é')", "null", DisplayName = "observed: a non-ASCII character")]
    [DataRow("unhex('')", "blob:X''", DisplayName = "observed: empty")]
    [DataRow("unhex(616263)", "blob:X'616263'", DisplayName = "observed: a number by its text")]
    [DataRow("unhex(1.5)", "null", DisplayName = "observed: a REAL's point is not hexadecimal")]
    [DataRow("unhex(x'3631')", "blob:X'61'", DisplayName = "observed: a BLOB by its text")]
    [DataRow("unhex(x'00')", "blob:X''", DisplayName = "observed: text stops at a NUL")]
    [DataRow("unhex(NULL)", "null", DisplayName = "lang_corefunc: NULL X")]
    [DataRow("unhex('61', NULL)", "null", DisplayName = "lang_corefunc: NULL Y")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("unhex()", "wrong number of arguments to function unhex()")]
    [DataRow("unhex('61', ' ', 'x')", "wrong number of arguments to function unhex()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
