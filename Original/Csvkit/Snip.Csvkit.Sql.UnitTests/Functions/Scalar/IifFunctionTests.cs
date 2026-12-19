namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>iif(B1,V1,...)</c> and <c>if()</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class IifFunctionTests
{
    [TestMethod]
    [DataRow("iif(1, 'y', 'n')", "text:y", DisplayName = "lang_corefunc: V1 when B1 is true")]
    [DataRow("iif(0, 'y', 'n')", "text:n", DisplayName = "lang_corefunc: the else value")]
    [DataRow("iif(NULL, 'y', 'n')", "text:n", DisplayName = "lang_corefunc: NULL is not true")]
    [DataRow("iif(0, 'y')", "null", DisplayName = "lang_corefunc: NULL with no else value")]
    [DataRow("iif(1, 'a', 0, 'b', 'c')", "text:a", DisplayName = "lang_corefunc: the first true condition")]
    [DataRow("iif(0, 'a', 1, 'b', 'c')", "text:b", DisplayName = "lang_corefunc: a later condition")]
    [DataRow("iif(0, 'a', 0, 'b', 'c')", "text:c", DisplayName = "lang_corefunc: the else value after pairs")]
    [DataRow("iif(0, 'a', 0, 'b')", "null", DisplayName = "lang_corefunc: pairs with no else value")]
    [DataRow("iif('1', 'y', 'n')", "text:y", DisplayName = "observed: numeric text is read as a number")]
    [DataRow("iif('x', 'y', 'n')", "text:n", DisplayName = "observed: other text is false")]
    [DataRow("iif(0.5, 'y', 'n')", "text:y", DisplayName = "observed: a REAL that is not zero")]
    [DataRow("\"if\"(1, 2, 3)", "integer:2", DisplayName = "lang_corefunc: if is an alias")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("iif()", "wrong number of arguments to function iif()")]
    [DataRow("iif(1)", "wrong number of arguments to function iif()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
