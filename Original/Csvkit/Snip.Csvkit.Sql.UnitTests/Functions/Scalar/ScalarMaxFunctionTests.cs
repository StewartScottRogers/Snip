namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// The scalar <c>max(X,Y,...)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class ScalarMaxFunctionTests
{
    [TestMethod]
    [DataRow("max(1, 2)", "integer:2", DisplayName = "lang_corefunc: the maximum value")]
    [DataRow("max(1, 2, 3)", "integer:3", DisplayName = "lang_corefunc: of several")]
    [DataRow("max('a', 1)", "text:a", DisplayName = "lang_corefunc: TEXT is greater than a number")]
    [DataRow("max(x'00', 'z')", "blob:X'00'", DisplayName = "lang_corefunc: a BLOB is greater than TEXT")]
    [DataRow("max('B', 'a')", "text:a", DisplayName = "lang_corefunc: BINARY collation")]
    [DataRow("max(1, 1.0)", "integer:1", DisplayName = "observed: of equals, the first")]
    [DataRow("max(1.0, 1)", "real:1.0", DisplayName = "observed: of equals, the first REAL")]
    [DataRow("max(1, NULL)", "null", DisplayName = "lang_corefunc: NULL if any argument is NULL")]
    [DataRow("max('a', x'00', 1, NULL)", "null", DisplayName = "lang_corefunc: NULL last")]
    [DataRow("max(NULL, NULL)", "null", DisplayName = "observed: all NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("max()", "wrong number of arguments to function max()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
