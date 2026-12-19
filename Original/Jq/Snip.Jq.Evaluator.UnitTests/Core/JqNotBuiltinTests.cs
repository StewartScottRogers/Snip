namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>not</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqNotBuiltinTests
{
    [TestMethod]
    [DataRow("[.[] | not]", "[null,false,true,0,\"\",[],{}]", "[true,true,false,false,false,false,false]")]
    public void Invoke_EachKind_MatchesJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
