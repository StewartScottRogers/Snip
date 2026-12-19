namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>instr(X,Y)</c>. Rows cite <c>lang_corefunc.html</c> (SQLite 3.50.4) or say "observed" for what the sqlite3 3.50.4 shell showed.
/// </summary>
[TestClass]
public sealed class InstrFunctionTests
{
    [TestMethod]
    [DataRow("instr('hello', 'l')", "integer:3", DisplayName = "lang_corefunc: first occurrence, from 1")]
    [DataRow("instr('hello', 'z')", "integer:0", DisplayName = "lang_corefunc: 0 when not found")]
    [DataRow("instr('héllo', 'l')", "integer:3", DisplayName = "lang_corefunc: counts characters")]
    [DataRow("instr(x'010203', x'03')", "integer:3", DisplayName = "lang_corefunc: two BLOBs count bytes")]
    [DataRow("instr(x'c3a961', x'61')", "integer:3", DisplayName = "lang_corefunc: bytes, not characters, for BLOBs")]
    [DataRow("instr('abc', x'62')", "integer:2", DisplayName = "lang_corefunc: a BLOB and a string as strings")]
    [DataRow("instr(x'616263', 'c')", "integer:3", DisplayName = "lang_corefunc: a string and a BLOB as strings")]
    [DataRow("instr(12345, 34)", "integer:3", DisplayName = "observed: numbers as text")]
    [DataRow("instr(1.5, '.')", "integer:2", DisplayName = "observed: a REAL as text")]
    [DataRow("instr('hello', '')", "integer:1", DisplayName = "observed: an empty Y at 1")]
    [DataRow("instr('', '')", "integer:1", DisplayName = "observed: empty in empty")]
    [DataRow("instr(x'', x'')", "integer:1", DisplayName = "observed: empty BLOBs")]
    [DataRow("instr(NULL, 'a')", "null", DisplayName = "lang_corefunc: NULL X")]
    [DataRow("instr('a', NULL)", "null", DisplayName = "lang_corefunc: NULL Y")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("instr('abc')", "wrong number of arguments to function instr()")]
    [DataRow("instr('abc', 'c', 'x')", "wrong number of arguments to function instr()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
