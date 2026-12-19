namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>upper(X)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class UpperFunctionTests
{
    [TestMethod]
    [DataRow("upper('abc')", "text:ABC", DisplayName = "lang_corefunc: ASCII to upper case")]
    [DataRow("upper('àbc')", "text:àBC", DisplayName = "lang_corefunc: only ASCII without ICU")]
    [DataRow("upper('ß')", "text:ß", DisplayName = "observed: no expansion")]
    [DataRow("upper(1.5)", "text:1.5", DisplayName = "observed: a REAL becomes TEXT")]
    [DataRow("upper(x'61')", "text:A", DisplayName = "observed: a BLOB by its text")]
    [DataRow("upper(NULL)", "null", DisplayName = "observed: NULL for NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("upper()", "wrong number of arguments to function upper()")]
    [DataRow("upper('a', 'b')", "wrong number of arguments to function upper()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
