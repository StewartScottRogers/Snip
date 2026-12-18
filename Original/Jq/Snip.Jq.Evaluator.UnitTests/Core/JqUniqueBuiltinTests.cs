namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>unique</c>; NaN never equals NaN. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqUniqueBuiltinTests
{
    [TestMethod]
    [DataRow("unique", "[3,\"a\",1,3,\"a\",null,[1],[1]]", "[null,1,3,\"a\",[1]]")]
    [DataRow("unique", "[]", "[]")]
    [DataRow("[1, nan, nan, 1] | unique", "null", "[null,null,1]")]
    [DataRow("unique", "\"x\"", ": string (\"x\") cannot be sorted, as it is not an array")]
    public void Invoke_ArraysAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
