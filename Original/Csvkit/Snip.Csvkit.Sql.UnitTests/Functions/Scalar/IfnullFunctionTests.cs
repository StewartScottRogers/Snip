namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>ifnull(X,Y)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class IfnullFunctionTests
{
    [TestMethod]
    [DataRow("ifnull(NULL, 'b')", "text:b", DisplayName = "lang_corefunc: the second when the first is NULL")]
    [DataRow("ifnull('a', 'b')", "text:a", DisplayName = "lang_corefunc: the first non-NULL")]
    [DataRow("ifnull(1.5, NULL)", "real:1.5", DisplayName = "lang_corefunc: a copy, type kept")]
    [DataRow("ifnull(NULL, NULL)", "null", DisplayName = "lang_corefunc: NULL if both are NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("ifnull(1)", "wrong number of arguments to function ifnull()")]
    [DataRow("ifnull(1, 2, 3)", "wrong number of arguments to function ifnull()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
