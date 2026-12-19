namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// The scalar <c>min(X,Y,...)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class ScalarMinFunctionTests
{
    [TestMethod]
    [DataRow("min(1, 2)", "integer:1", DisplayName = "lang_corefunc: the minimum value")]
    [DataRow("min('b', 'a', 'c')", "text:a", DisplayName = "lang_corefunc: of several")]
    [DataRow("min('a', 'B')", "text:B", DisplayName = "lang_corefunc: BINARY collation")]
    [DataRow("min(x'01', x'0101')", "blob:X'01'", DisplayName = "observed: a shorter BLOB is less")]
    [DataRow("min(1, 1.0)", "real:1.0", DisplayName = "observed: of equals, the last")]
    [DataRow("min(1.0, 1)", "integer:1", DisplayName = "observed: of equals, the last INTEGER")]
    [DataRow("min(NULL, 1)", "null", DisplayName = "lang_corefunc: NULL if any argument is NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("min()", "wrong number of arguments to function min()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
