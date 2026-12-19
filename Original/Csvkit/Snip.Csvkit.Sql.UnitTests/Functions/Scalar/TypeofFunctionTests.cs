namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>typeof(X)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class TypeofFunctionTests
{
    [TestMethod]
    [DataRow("typeof(1)", "text:integer", DisplayName = "lang_corefunc: integer")]
    [DataRow("typeof(1.5)", "text:real", DisplayName = "lang_corefunc: real")]
    [DataRow("typeof('a')", "text:text", DisplayName = "lang_corefunc: text")]
    [DataRow("typeof(x'00')", "text:blob", DisplayName = "lang_corefunc: blob")]
    [DataRow("typeof(NULL)", "text:null", DisplayName = "lang_corefunc: null")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("typeof()", "wrong number of arguments to function typeof()")]
    [DataRow("typeof(1, 2)", "wrong number of arguments to function typeof()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
