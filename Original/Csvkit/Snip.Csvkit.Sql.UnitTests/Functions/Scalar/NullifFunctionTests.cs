namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>nullif(X,Y)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class NullifFunctionTests
{
    [TestMethod]
    [DataRow("nullif(1, 1)", "null", DisplayName = "lang_corefunc: NULL when the same")]
    [DataRow("nullif(1, 2)", "integer:1", DisplayName = "lang_corefunc: X when different")]
    [DataRow("nullif(1, 1.0)", "null", DisplayName = "observed: an INTEGER equals the same REAL")]
    [DataRow("nullif(1, '1')", "integer:1", DisplayName = "observed: no type conversion")]
    [DataRow("nullif('a', 'A')", "text:a", DisplayName = "lang_corefunc: BINARY collation")]
    [DataRow("nullif(NULL, 1)", "null", DisplayName = "observed: NULL X")]
    [DataRow("nullif(1, NULL)", "integer:1", DisplayName = "observed: NULL Y differs")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("nullif(1)", "wrong number of arguments to function nullif()")]
    [DataRow("nullif(1, 2, 3)", "wrong number of arguments to function nullif()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
