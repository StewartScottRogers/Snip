namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>substr(X,Y,Z)</c>, <c>substr(X,Y)</c> and <c>substring</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class SubstrFunctionTests
{
    [TestMethod]
    [DataRow("substr('hello', 2, 3)", "text:ell", DisplayName = "lang_corefunc: Z characters from the Y-th")]
    [DataRow("substr('hello', 2)", "text:ello", DisplayName = "lang_corefunc: Z omitted runs to the end")]
    [DataRow("substr('hello', -2)", "text:lo", DisplayName = "lang_corefunc: a negative Y counts from the right")]
    [DataRow("substr('hello', -2, 1)", "text:l", DisplayName = "lang_corefunc: negative Y with Z")]
    [DataRow("substr('hello', 3, -2)", "text:he", DisplayName = "lang_corefunc: a negative Z takes the characters before")]
    [DataRow("substr('hello', 2, -1)", "text:h", DisplayName = "lang_corefunc: one before")]
    [DataRow("substr('hello', 3, -5)", "text:he", DisplayName = "observed: a negative Z stops at the start")]
    [DataRow("substr('hello', 6, -3)", "text:llo", DisplayName = "observed: before the end")]
    [DataRow("substr('héllo', 2, 2)", "text:él", DisplayName = "lang_corefunc: a string counts characters")]
    [DataRow("substr('a' || char(128512) || 'b', 2, 1)", "text:😀", DisplayName = "lang_corefunc: a character outside the BMP")]
    [DataRow("substr(x'01020304', 2, 2)", "blob:X'0203'", DisplayName = "lang_corefunc: a BLOB counts bytes")]
    [DataRow("substr(x'c3a9', 1, 1)", "blob:X'C3'", DisplayName = "lang_corefunc: bytes, not characters, of a BLOB")]
    [DataRow("substr(x'01020304', -1)", "blob:X'04'", DisplayName = "observed: a BLOB from the right")]
    [DataRow("substr(x'0102', 5)", "blob:X''", DisplayName = "observed: past a BLOB's end")]
    [DataRow("substr(x'', 1)", "null", DisplayName = "observed: an empty BLOB is NULL")]
    [DataRow("substr('', 1)", "text:", DisplayName = "observed: an empty string is empty")]
    [DataRow("substr(12345, 2, 2)", "text:23", DisplayName = "observed: a number by its text")]
    [DataRow("substr(1.5, 1, 2)", "text:1.", DisplayName = "observed: a REAL by its text")]
    [DataRow("substr('hello', 0)", "text:hello", DisplayName = "observed: position 0 from the start")]
    [DataRow("substr('hello', 0, 2)", "text:h", DisplayName = "observed: position 0 lies before the first character")]
    [DataRow("substr('hello', 0, -1)", "text:", DisplayName = "observed: nothing before position 0")]
    [DataRow("substr('hello', 1, -1)", "text:", DisplayName = "observed: nothing before the first")]
    [DataRow("substr('hello', 1, 0)", "text:", DisplayName = "observed: Z of 0")]
    [DataRow("substr('hello', 10)", "text:", DisplayName = "observed: past the end")]
    [DataRow("substr('hello', -10, 3)", "text:", DisplayName = "observed: before the start")]
    [DataRow("substr('hello', -10, 12)", "text:hello", DisplayName = "observed: across the start")]
    [DataRow("substr('abc', '2')", "text:bc", DisplayName = "observed: Y as an integer")]
    [DataRow("substr('abc', 2.7)", "text:bc", DisplayName = "observed: a REAL Y is truncated")]
    [DataRow("substr('abc', 1.5, 1.9)", "text:a", DisplayName = "observed: a REAL Z is truncated")]
    [DataRow("substr('hello', '2x', '2y')", "text:el", DisplayName = "observed: text by integer prefix")]
    [DataRow("substr('abc', 'x')", "text:abc", DisplayName = "observed: text without a number is 0")]
    [DataRow("substr('hello', -1000000004)", "text:h", DisplayName = "observed: an omitted Z is a billion")]
    [DataRow("substr('hello', -1000000003)", "text:he", DisplayName = "observed: an omitted Z is a billion, one more")]
    [DataRow("substr('hello', 9223372036854775807)", "text:", DisplayName = "observed: the largest Y")]
    [DataRow("substr('hello', -9223372036854775808)", "text:", DisplayName = "observed: the smallest Y")]
    [DataRow("substr('hello', 9223372036854775807, -9223372036854775808)", "text:hello", DisplayName = "observed: no overflow")]
    [DataRow("substr('hello', -9223372036854775808, 9223372036854775807)", "text:hell", DisplayName = "observed: no overflow from the right")]
    [DataRow("substr('hello', 2, -9223372036854775808)", "text:h", DisplayName = "observed: the smallest Z")]
    [DataRow("substring('hello', 2, 3)", "text:ell", DisplayName = "lang_corefunc: substring is an alias")]
    [DataRow("substring('hello', 2)", "text:ello", DisplayName = "lang_corefunc: substring of two arguments")]
    [DataRow("substr(NULL, 1)", "null", DisplayName = "observed: NULL X")]
    [DataRow("substr('abc', NULL)", "null", DisplayName = "observed: NULL Y")]
    [DataRow("substr('abc', 1, NULL)", "null", DisplayName = "observed: NULL Z")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("substr('abc')", "wrong number of arguments to function substr()")]
    [DataRow("substr('abc', 1, 2, 3)", "wrong number of arguments to function substr()")]
    [DataRow("substring('abc')", "wrong number of arguments to function substring()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
