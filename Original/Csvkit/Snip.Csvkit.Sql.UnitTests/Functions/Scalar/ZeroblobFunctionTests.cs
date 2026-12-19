namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>zeroblob(N)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class ZeroblobFunctionTests
{
    [TestMethod]
    [DataRow("zeroblob(3)", "blob:X'000000'", DisplayName = "lang_corefunc: N bytes of 0x00")]
    [DataRow("zeroblob(0)", "blob:X''", DisplayName = "observed: zero bytes")]
    [DataRow("zeroblob(-1)", "blob:X''", DisplayName = "observed: a negative N is empty")]
    [DataRow("zeroblob(NULL)", "blob:X''", DisplayName = "observed: NULL is 0")]
    [DataRow("zeroblob('2')", "blob:X'0000'", DisplayName = "observed: text as an integer")]
    [DataRow("zeroblob(2.9)", "blob:X'0000'", DisplayName = "observed: a REAL truncated")]
    [DataRow("zeroblob('abc')", "blob:X''", DisplayName = "observed: text without a number is 0")]
    [DataRow("zeroblob(x'32')", "blob:X'0000'", DisplayName = "observed: a BLOB by its text")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("zeroblob(1000000001)", "string or blob too big")]
    [DataRow("zeroblob(9223372036854775807)", "string or blob too big")]
    [DataRow("zeroblob()", "wrong number of arguments to function zeroblob()")]
    [DataRow("zeroblob(1, 2)", "wrong number of arguments to function zeroblob()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
