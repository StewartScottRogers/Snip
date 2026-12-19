namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>rtrim(X)</c> and <c>rtrim(X,Y)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class RtrimFunctionTests
{
    [TestMethod]
    [DataRow("rtrim('  ab  ')", "text:  ab", DisplayName = "lang_corefunc: spaces from the right")]
    [DataRow("rtrim('xyabyx', 'xy')", "text:xyab", DisplayName = "lang_corefunc: the characters of Y from the right")]
    [DataRow("rtrim(x'616262', 'b')", "text:a", DisplayName = "observed: a BLOB as text, TEXT result")]
    [DataRow("rtrim(NULL)", "null", DisplayName = "observed: NULL X")]
    [DataRow("rtrim('ab', NULL)", "null", DisplayName = "observed: NULL Y")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("rtrim()", "wrong number of arguments to function rtrim()")]
    [DataRow("rtrim('a', 'b', 'c')", "wrong number of arguments to function rtrim()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
