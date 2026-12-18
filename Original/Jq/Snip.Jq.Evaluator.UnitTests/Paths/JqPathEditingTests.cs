using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Paths;
using Snip.Jq.Evaluator.UnitTests.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Paths;

/// <summary>
/// The path editing primitives, pinned to what jq-1.8.2's <c>getpath</c>, <c>setpath</c> and <c>delpaths</c> builtins
/// (thin wrappers over them) give, measured with <c>jq -c</c> on the same input.
/// </summary>
[TestClass]
public sealed class JqPathEditingTests
{
    [TestMethod]
    [DataRow("{\"a\":1}", "[]", "{\"a\":1}")]
    [DataRow("{\"a\":1}", "[[]]", "null")]
    [DataRow("[1,2,3]", "[[{\"start\":\"a\",\"end\":1}]]", ": Array/string slice indices must be integers")]
    [DataRow("[1,2,3]", "[[{\"start\":1}]]", ": Array/string slice indices must be integers")]
    [DataRow("{\"a\":1}", "[[0]]", ": Cannot delete number field of object")]
    [DataRow("[1,2]", "[[\"a\"]]", ": Cannot delete string element of array")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2,\"d\":3}}", "[[\"a\"],[\"b\",\"c\"]]", "{\"b\":{\"d\":3}}")]
    [DataRow("[1,2,3]", "[[-1],[-1.5],[0.5]]", "[2]")]
    [DataRow("[1,2,3]", "[[-0.5]]", "[1,2,3]")]
    [DataRow("[1,2,3]", "[[-9]]", "[1,2,3]")]
    [DataRow("[1,2,3]", "[[{\"start\":null,\"end\":1}]]", "[2,3]")]
    [DataRow("[1,2,3]", "[[{\"start\":1,\"end\":null}]]", "[1]")]
    [DataRow("null", "1", ": Paths must be specified as an array")]
    [DataRow("null", "[1]", ": Path must be specified as array, not number")]
    public void DeletePaths_Paths_MatchesJqDelpaths(string root, string paths, string expected)
    {
        string actual = Outcome(() => JqPathEditing.DeletePaths(Read(root), Read(paths)));

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void DeletePaths_NotANumberIndex_DeletesNothing()
    {
        JqValue paths = new JqArray([new JqArray([new JqNumber(double.NaN)])]);

        JqValue actual = JqPathEditing.DeletePaths(Read("[1,2,3]"), paths);

        Assert.AreEqual("[1,2,3]", JqProgramRunner.Dump(actual));
    }

    [TestMethod]
    [DataRow("null", "1", "2", ": Path must be specified as an array")]
    [DataRow("null", "[]", "2", "2")]
    [DataRow("null", "[\"a\",1]", "2", "{\"a\":[null,2]}")]
    public void SetPath_Path_MatchesJqSetpath(string root, string path, string value, string expected)
    {
        string actual = Outcome(() => JqPathEditing.SetPath(Read(root), Read(path), Read(value)));

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("null", "[\"a\",0,\"b\"]", "null")]
    [DataRow("null", "\"a\"", ": Path must be specified as an array")]
    public void GetPath_Path_MatchesJqGetpath(string root, string path, string expected)
    {
        string actual = Outcome(() => JqPathEditing.GetPath(Read(root), Read(path)));

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void EveryMethod_NullValue_IsRefused()
    {
        JqValue value = JqValue.Null;

        Assert.ThrowsExactly<ArgumentNullException>(() => JqPathEditing.GetPath(null!, value));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqPathEditing.SetPath(null!, value, value));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqPathEditing.SetPath(value, value, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqPathEditing.DeletePaths(null!, value));
    }

    private static JqValue Read(string json) => JqProgramRunner.ReadAll(json).Single();

    private static string Outcome(Func<JqValue> edit)
    {
        try
        {
            return JqProgramRunner.Dump(edit());
        }
        catch (JqError error)
        {
            return ": " + error.Message;
        }
    }
}
