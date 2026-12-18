namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>type</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqTypeBuiltinTests
{
    [TestMethod]
    [DataRow("[.[] | type]", "[null,true,false,1,\"a\",[],{}]", "[\"null\",\"boolean\",\"boolean\",\"number\",\"string\",\"array\",\"object\"]")]
    public void Invoke_EachKind_MatchesJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
