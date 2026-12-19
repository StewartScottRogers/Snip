namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>replace(X,Y,Z)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class ReplaceFunctionTests
{
    [TestMethod]
    [DataRow("replace('abcabc', 'b', 'XY')", "text:aXYcaXYc", DisplayName = "lang_corefunc: every instance replaced")]
    [DataRow("replace('abc', '', 'X')", "text:abc", DisplayName = "lang_corefunc: an empty Y returns X")]
    [DataRow("replace('ABC', 'b', 'x')", "text:ABC", DisplayName = "lang_corefunc: BINARY collation")]
    [DataRow("replace('aaa', 'aa', 'b')", "text:ba", DisplayName = "observed: matches do not overlap")]
    [DataRow("replace('abc', 'abc', '')", "text:", DisplayName = "observed: replaced by nothing")]
    [DataRow("replace(12312, 1, 9)", "text:92392", DisplayName = "observed: numbers as text")]
    [DataRow("replace(x'616263', 'b', 'X')", "text:aXc", DisplayName = "observed: a BLOB as text, TEXT result")]
    [DataRow("replace('abc', x'62', 'X')", "text:aXc", DisplayName = "observed: a BLOB pattern as text")]
    [DataRow("replace(x'61', '', 'b')", "text:a", DisplayName = "observed: unchanged X is TEXT")]
    [DataRow("replace(NULL, 'a', 'b')", "null", DisplayName = "observed: NULL X")]
    [DataRow("replace('abc', NULL, 'b')", "null", DisplayName = "observed: NULL Y")]
    [DataRow("replace('abc', 'b', NULL)", "null", DisplayName = "observed: NULL Z")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("replace('a', 'b')", "wrong number of arguments to function replace()")]
    [DataRow("replace('a', 'b', 'c', 'd')", "wrong number of arguments to function replace()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
