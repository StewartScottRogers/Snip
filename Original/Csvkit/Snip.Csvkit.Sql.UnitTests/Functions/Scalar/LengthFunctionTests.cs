namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>length(X)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class LengthFunctionTests
{
    [TestMethod]
    [DataRow("length('abc')", "integer:3", DisplayName = "lang_corefunc: characters of a string")]
    [DataRow("length('héllo')", "integer:5", DisplayName = "lang_corefunc: characters, not bytes")]
    [DataRow("length(char(128512))", "integer:1", DisplayName = "lang_corefunc: a character outside the BMP is one")]
    [DataRow("length('a' || char(0) || 'b')", "integer:1", DisplayName = "lang_corefunc: characters prior to the first NUL")]
    [DataRow("length(x'0102ff')", "integer:3", DisplayName = "lang_corefunc: bytes of a BLOB")]
    [DataRow("length(123)", "integer:3", DisplayName = "lang_corefunc: a number by its text")]
    [DataRow("length(-1.5)", "integer:4", DisplayName = "observed: a REAL by its text")]
    [DataRow("length(1e100)", "integer:8", DisplayName = "observed: 1.0e+100")]
    [DataRow("length('')", "integer:0", DisplayName = "observed: empty")]
    [DataRow("length(NULL)", "null", DisplayName = "lang_corefunc: NULL for NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("length()", "wrong number of arguments to function length()")]
    [DataRow("length(1, 2)", "wrong number of arguments to function length()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
