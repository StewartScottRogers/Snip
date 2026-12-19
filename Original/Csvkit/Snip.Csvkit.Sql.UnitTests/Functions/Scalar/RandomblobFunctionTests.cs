using Snip.Csvkit.Sql.Functions.Scalar;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>randomblob(N)</c>, <c>lang_corefunc.html</c> (SQLite 3.50.4): "an N-byte blob containing pseudo-random bytes. If N
/// is less than 1 then a 1-byte random blob is returned." Its bytes cannot be compared with SQLite's, so the tests pin
/// the length and type through the registry and the bytes through a given source. Rows marked observed come from the
/// sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class RandomblobFunctionTests
{
    [TestMethod]
    [DataRow("length(randomblob(4))", "integer:4", DisplayName = "lang_corefunc: N bytes")]
    [DataRow("length(randomblob(0))", "integer:1", DisplayName = "lang_corefunc: 1 byte when N is less than 1")]
    [DataRow("length(randomblob(-5))", "integer:1", DisplayName = "lang_corefunc: 1 byte for a negative N")]
    [DataRow("length(randomblob(NULL))", "integer:1", DisplayName = "observed: NULL is 0, so 1 byte")]
    [DataRow("length(randomblob('3'))", "integer:3", DisplayName = "observed: text as an integer")]
    [DataRow("length(randomblob(2.5))", "integer:2", DisplayName = "observed: a REAL truncated")]
    [DataRow("typeof(randomblob(NULL))", "text:blob", DisplayName = "lang_corefunc: a BLOB")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = ScalarCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Invoke_GivenBytes_ReturnsThem()
    {
        RandomblobFunction randomblob = new(bytes => bytes.Fill(0xAB));

        string value = StoredValues.Describe(randomblob.Invoke([SqlValue.FromInteger(2)]));

        Assert.AreEqual("blob:X'ABAB'", value);
    }

    [TestMethod]
    [DataRow("randomblob(1000000001)", "string or blob too big", DisplayName = "observed: past a billion bytes")]
    [DataRow("randomblob()", "wrong number of arguments to function randomblob()")]
    [DataRow("randomblob(1, 2)", "wrong number of arguments to function randomblob()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
