namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>ltrim(X)</c> and <c>ltrim(X,Y)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class LtrimFunctionTests
{
    [TestMethod]
    [DataRow("ltrim('  ab  ')", "text:ab  ", DisplayName = "lang_corefunc: spaces from the left")]
    [DataRow("ltrim('xyabyx', 'yx')", "text:abyx", DisplayName = "lang_corefunc: the characters of Y from the left")]
    [DataRow("ltrim(12.5, '12')", "text:.5", DisplayName = "observed: numbers as text")]
    [DataRow("ltrim('')", "text:", DisplayName = "observed: empty")]
    [DataRow("ltrim(NULL)", "null", DisplayName = "observed: NULL X")]
    [DataRow("ltrim('ab', NULL)", "null", DisplayName = "observed: NULL Y")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("ltrim()", "wrong number of arguments to function ltrim()")]
    [DataRow("ltrim('a', 'b', 'c')", "wrong number of arguments to function ltrim()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
