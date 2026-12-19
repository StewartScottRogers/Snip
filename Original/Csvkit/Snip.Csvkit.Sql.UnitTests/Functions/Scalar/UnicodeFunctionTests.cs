namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>unicode(X)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class UnicodeFunctionTests
{
    [TestMethod]
    [DataRow("unicode('A')", "integer:65", DisplayName = "lang_corefunc: the first character's code point")]
    [DataRow("unicode('é')", "integer:233", DisplayName = "lang_corefunc: a non-ASCII character")]
    [DataRow("unicode(char(128512))", "integer:128512", DisplayName = "lang_corefunc: outside the BMP")]
    [DataRow("unicode(65)", "integer:54", DisplayName = "observed: a number by its text")]
    [DataRow("unicode(x'41')", "integer:65", DisplayName = "observed: a BLOB by its text")]
    [DataRow("unicode('')", "null", DisplayName = "observed: NULL for empty")]
    [DataRow("unicode(x'')", "null", DisplayName = "observed: NULL for an empty BLOB")]
    [DataRow("unicode(NULL)", "null", DisplayName = "observed: NULL for NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("unicode()", "wrong number of arguments to function unicode()")]
    [DataRow("unicode('a', 'b')", "wrong number of arguments to function unicode()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
