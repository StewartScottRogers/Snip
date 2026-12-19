namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>trim(X)</c> and <c>trim(X,Y)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class TrimFunctionTests
{
    [TestMethod]
    [DataRow("trim('  ab  ')", "text:ab", DisplayName = "lang_corefunc: spaces from both ends")]
    [DataRow("trim('xyabyx', 'xy')", "text:ab", DisplayName = "lang_corefunc: the characters of Y")]
    [DataRow("trim('xxabxx', 'x')", "text:ab", DisplayName = "lang_corefunc: every repeat")]
    [DataRow("trim(' 	ab	 ')", "text:	ab	", DisplayName = "lang_corefunc: only spaces by default")]
    [DataRow("trim('ééaéé', 'é')", "text:a", DisplayName = "observed: characters, not bytes")]
    [DataRow("trim('ab', '')", "text:ab", DisplayName = "observed: an empty Y removes nothing")]
    [DataRow("trim('  ', ' ')", "text:", DisplayName = "observed: everything")]
    [DataRow("trim(123, 1)", "text:23", DisplayName = "observed: numbers as text")]
    [DataRow("trim(' x ', 1.5)", "text: x ", DisplayName = "observed: a REAL Y as text")]
    [DataRow("trim(x'202061')", "text:a", DisplayName = "observed: a BLOB as text")]
    [DataRow("trim(NULL)", "null", DisplayName = "observed: NULL X")]
    [DataRow("trim('ab', NULL)", "null", DisplayName = "observed: NULL Y")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("trim()", "wrong number of arguments to function trim()")]
    [DataRow("trim('a', 'b', 'c')", "wrong number of arguments to function trim()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
