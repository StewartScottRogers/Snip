namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>bsearch(target)</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqBsearchBuiltinTests
{
    [TestMethod]
    [DataRow("[bsearch(0,1,2,3,4,2.5)]", "[1,2,3]", "[-1,0,1,2,-4,-3]")]
    [DataRow("bsearch(1)", "[]", "-1")]
    [DataRow("[nan] | bsearch(nan)", "null", "-1")]
    [DataRow("bsearch(1)", "\"a\"", ": string (\"a\") cannot be searched from")]
    [DataRow("bsearch(1)", "{\"a\":1}", ": object ({\"a\":1}) cannot be searched from")]
    public void Invoke_TargetsAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
