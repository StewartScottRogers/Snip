namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>isinfinite</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqIsInfiniteBuiltinTests
{
    [TestMethod]
    [DataRow("[1, nan, infinite, -infinite, 0, 1e-310, \"a\", null] | [.[] | isinfinite]", "null", "[false,false,true,true,false,false,false,false]")]
    public void Invoke_EachValue_MatchesJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
