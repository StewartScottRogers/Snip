namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>has(key)</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqHasBuiltinTests
{
    [TestMethod]
    [DataRow("[has(\"a\"), has(\"b\")]", "{\"a\":1}", "[true,false]")]
    [DataRow("[has(0), has(2), has(-1), has(1.5), has(nan)]", "[1,2]", "[true,false,false,true,false]")]
    [DataRow("has(\"a\")", "null", "false")]
    [DataRow("has(0)", "{\"a\":1}", ": Cannot check whether object has a number key")]
    [DataRow("has(\"a\")", "[1]", ": Cannot check whether array has a string key")]
    [DataRow("has(0)", "\"x\"", ": Cannot check whether string has a number key")]
    public void Invoke_KeysAndIndices_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
