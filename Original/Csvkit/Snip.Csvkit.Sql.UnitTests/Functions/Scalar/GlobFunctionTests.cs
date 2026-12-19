namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>glob(X,Y)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class GlobFunctionTests
{
    [TestMethod]
    [DataRow("glob('a*', 'abc')", "integer:1", DisplayName = "lang_corefunc: Y GLOB X, the pattern first")]
    [DataRow("glob('a*', 'ABC')", "integer:0", DisplayName = "lang_corefunc: case sensitive")]
    [DataRow("glob('[a-c]?', 'bz')", "integer:1", DisplayName = "observed: sets and ?")]
    [DataRow("glob('', '')", "integer:1", DisplayName = "observed: empty matches empty")]
    [DataRow("glob(NULL, 'a')", "null", DisplayName = "observed: NULL pattern")]
    [DataRow("glob('a', NULL)", "null", DisplayName = "observed: NULL string")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("glob('a')", "wrong number of arguments to function glob()")]
    [DataRow("glob('a', 'a', 'a')", "wrong number of arguments to function glob()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
