namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>char(X1,X2,...,XN)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class CharFunctionTests
{
    [TestMethod]
    [DataRow("char(72, 105)", "text:Hi", DisplayName = "lang_corefunc: characters of the code points")]
    [DataRow("char(233)", "text:é", DisplayName = "lang_corefunc: a non-ASCII code point")]
    [DataRow("char(128512)", "text:😀", DisplayName = "lang_corefunc: outside the BMP")]
    [DataRow("char(1114111) = char(0x10FFFF)", "integer:1", DisplayName = "observed: the largest code point")]
    [DataRow("char()", "text:", DisplayName = "observed: no arguments, the empty string")]
    [DataRow("length(char(65, 0, 66))", "integer:1", DisplayName = "observed: 0 is a NUL character")]
    [DataRow("hex(char(72, NULL, 105))", "text:480069", DisplayName = "observed: NULL is a NUL character")]
    [DataRow("char('72')", "text:H", DisplayName = "observed: text as an integer")]
    [DataRow("char(72.9)", "text:H", DisplayName = "observed: a REAL truncated")]
    [DataRow("hex(char('abc'))", "text:00", DisplayName = "observed: text without a number is 0")]
    [DataRow("hex(char(-1))", "text:EFBFBD", DisplayName = "observed: a negative code point is U+FFFD")]
    [DataRow("hex(char(1114112))", "text:EFBFBD", DisplayName = "observed: past U+10FFFF is U+FFFD")]
    [DataRow("hex(char(4294967361))", "text:EFBFBD", DisplayName = "observed: not wrapped to 32 bits")]
    [DataRow("hex(char(55296))", "text:EFBFBD", DisplayName = "a surrogate is U+FFFD (SQLite writes ED A080, which .NET text cannot hold)")]
    [DataRow("hex(char(65534))", "text:EFBFBE", DisplayName = "observed: a noncharacter is kept")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("char(*)", "wrong number of arguments to function char()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
