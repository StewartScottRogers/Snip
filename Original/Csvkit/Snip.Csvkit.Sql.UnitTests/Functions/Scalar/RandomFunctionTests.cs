using Snip.Csvkit.Sql.Functions.Scalar;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// <c>random()</c>, <c>lang_corefunc.html</c> (SQLite 3.50.4): "a pseudo-random integer between -9223372036854775808 and
/// +9223372036854775807". Its value cannot be compared with SQLite's, so the tests pin its type through the registry and
/// its bytes through a given source.
/// </summary>
[TestClass]
public sealed class RandomFunctionTests
{
    [TestMethod]
    public void Evaluate_Call_IsAnInteger()
    {
        string type = ScalarCalls.Describe("typeof(random())");

        Assert.AreEqual("text:integer", type, "lang_corefunc: an integer.");
    }

    [TestMethod]
    public void Evaluate_TwoCalls_Differ()
    {
        string comparison = ScalarCalls.Describe("random() = random()");

        Assert.AreEqual("integer:0", comparison, "Two random 64-bit integers are equal with chance 2^-64.");
    }

    [TestMethod]
    public void Invoke_GivenBytes_ReadsThemAsALittleEndianInteger()
    {
        byte[] source = [1, 2, 3, 4, 5, 6, 7, 0x88];
        RandomFunction random = new(source.CopyTo);

        string value = StoredValues.Describe(random.Invoke([]));

        Assert.AreEqual("integer:-8644934341102468607", value, "Eight bytes, so the whole 64-bit range, negatives too.");
    }

    [TestMethod]
    [DataRow("random(1)", "wrong number of arguments to function random()")]
    public void Evaluate_BadCall_IsSqlitesError(string sql, string expected)
    {
        string message = ScalarCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
