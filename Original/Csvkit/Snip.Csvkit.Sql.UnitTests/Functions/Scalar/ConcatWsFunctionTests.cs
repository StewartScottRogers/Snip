namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>concat_ws(SEP,X,...)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class ConcatWsFunctionTests
{
    [TestMethod]
    [DataRow("concat_ws(',', 'a', NULL, 'b')", "text:a,b", DisplayName = "lang_corefunc: SEP between non-NULL arguments")]
    [DataRow("concat_ws(',', 'a')", "text:a", DisplayName = "lang_corefunc: one argument, no separator")]
    [DataRow("concat_ws(',', NULL, NULL)", "text:", DisplayName = "lang_corefunc: the empty string when all are NULL")]
    [DataRow("concat_ws(NULL, 'a', 'b')", "null", DisplayName = "lang_corefunc: NULL when SEP is NULL")]
    [DataRow("concat_ws(1, 2, 3)", "text:213", DisplayName = "observed: numbers as text")]
    [DataRow("concat_ws('', 'a', 'b')", "text:ab", DisplayName = "observed: an empty separator")]
    [DataRow("concat_ws(x'2c', 'a', 'b')", "text:a,b", DisplayName = "observed: a BLOB separator by its text")]
    [DataRow("concat_ws(',', '', 'b')", "text:b", DisplayName = "observed: no separator before anything is written")]
    [DataRow("concat_ws(',', x'', 'b')", "text:b", DisplayName = "observed: an empty BLOB writes nothing")]
    [DataRow("concat_ws(',', 'a', '', 'b')", "text:a,,b", DisplayName = "observed: a later empty string gets a separator")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("concat_ws()", "wrong number of arguments to function concat_ws()")]
    [DataRow("concat_ws(',')", "wrong number of arguments to function concat_ws()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
