namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>coalesce(X,Y,...)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class CoalesceFunctionTests
{
    [TestMethod]
    [DataRow("coalesce(NULL, 2, 3)", "integer:2", DisplayName = "lang_corefunc: the first non-NULL argument")]
    [DataRow("coalesce(1, 2)", "integer:1", DisplayName = "lang_corefunc: the first already")]
    [DataRow("coalesce(NULL, NULL, 3)", "integer:3", DisplayName = "lang_corefunc: the last")]
    [DataRow("coalesce(NULL, 'a')", "text:a", DisplayName = "lang_corefunc: a copy, type kept")]
    [DataRow("coalesce(NULL, NULL)", "null", DisplayName = "lang_corefunc: NULL if all are NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("coalesce()", "wrong number of arguments to function coalesce()")]
    [DataRow("coalesce(1)", "wrong number of arguments to function coalesce()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
