namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>like(X,Y)</c> and <c>like(X,Y,Z)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class LikeFunctionTests
{
    [TestMethod]
    [DataRow("like('a%', 'ABC')", "integer:1", DisplayName = "lang_corefunc: Y LIKE X, the pattern first")]
    [DataRow("like('a%', 'xbc')", "integer:0", DisplayName = "lang_corefunc: no match")]
    [DataRow("like('a_c', 'abc')", "integer:1", DisplayName = "lang_corefunc: _ is one character")]
    [DataRow("like('a!%', 'a%', '!')", "integer:1", DisplayName = "lang_corefunc: Y LIKE X ESCAPE Z")]
    [DataRow("like('a!%', 'ab', '!')", "integer:0", DisplayName = "lang_corefunc: an escaped percent is literal")]
    [DataRow("like('', '')", "integer:1", DisplayName = "observed: empty matches empty")]
    [DataRow("like(1, 1)", "integer:1", DisplayName = "observed: numbers as text")]
    [DataRow("like(NULL, 'a')", "null", DisplayName = "observed: NULL pattern")]
    [DataRow("like('a', NULL)", "null", DisplayName = "observed: NULL string")]
    [DataRow("like('a%', 'ab', NULL)", "null", DisplayName = "observed: NULL escape")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("like('a%', 'ab', 'xy')", "ESCAPE expression must be a single character")]
    [DataRow("like(NULL, 'a', 'xy')", "ESCAPE expression must be a single character")]
    [DataRow("like('a', 'a', '')", "ESCAPE expression must be a single character")]
    [DataRow("like('a%')", "wrong number of arguments to function like()")]
    [DataRow("like('a', 'b', 'c', 'd')", "wrong number of arguments to function like()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
