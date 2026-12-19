namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>lower(X)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class LowerFunctionTests
{
    [TestMethod]
    [DataRow("lower('ABC')", "text:abc", DisplayName = "lang_corefunc: ASCII to lower case")]
    [DataRow("lower('ÀBC')", "text:Àbc", DisplayName = "lang_corefunc: only ASCII without ICU")]
    [DataRow("lower(12)", "text:12", DisplayName = "observed: a number becomes TEXT")]
    [DataRow("lower(x'41')", "text:a", DisplayName = "observed: a BLOB by its text")]
    [DataRow("lower('')", "text:", DisplayName = "observed: empty")]
    [DataRow("lower(NULL)", "null", DisplayName = "observed: NULL for NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("lower()", "wrong number of arguments to function lower()")]
    [DataRow("lower('ABC', 1)", "wrong number of arguments to function lower()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
