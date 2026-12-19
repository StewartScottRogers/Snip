namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>concat(X,...)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class ConcatFunctionTests
{
    [TestMethod]
    [DataRow("concat('a', NULL, 'b', 1, 2.5)", "text:ab12.5", DisplayName = "lang_corefunc: non-NULL arguments as text")]
    [DataRow("concat('a')", "text:a", DisplayName = "lang_corefunc: one argument")]
    [DataRow("concat(NULL)", "text:", DisplayName = "lang_corefunc: the empty string when all are NULL")]
    [DataRow("concat(NULL, NULL)", "text:", DisplayName = "lang_corefunc: all NULL")]
    [DataRow("concat(1.0, 2)", "text:1.02", DisplayName = "observed: a REAL by its text")]
    [DataRow("concat(x'6162', 'c')", "text:abc", DisplayName = "observed: a BLOB by its text")]
    [DataRow("concat(x'')", "text:", DisplayName = "observed: an empty BLOB, TEXT result")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("concat()", "wrong number of arguments to function concat()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
