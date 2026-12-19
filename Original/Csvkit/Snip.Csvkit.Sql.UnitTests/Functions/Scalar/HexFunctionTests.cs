namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>hex(X)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class HexFunctionTests
{
    [TestMethod]
    [DataRow("hex(x'00ff')", "text:00FF", DisplayName = "lang_corefunc: a BLOB in upper-case hexadecimal")]
    [DataRow("hex('abc')", "text:616263", DisplayName = "lang_corefunc: a string by its UTF-8 bytes")]
    [DataRow("hex('é')", "text:C3A9", DisplayName = "lang_corefunc: UTF-8")]
    [DataRow("hex(12)", "text:3132", DisplayName = "lang_corefunc: a number by its text")]
    [DataRow("hex(-1.5)", "text:2D312E35", DisplayName = "observed: a REAL by its text")]
    [DataRow("hex('')", "text:", DisplayName = "observed: empty")]
    [DataRow("hex(NULL)", "text:", DisplayName = "observed: NULL is the empty string")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("hex()", "wrong number of arguments to function hex()")]
    [DataRow("hex(1, 2)", "wrong number of arguments to function hex()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
