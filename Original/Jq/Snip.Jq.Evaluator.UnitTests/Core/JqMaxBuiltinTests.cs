namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>max</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqMaxBuiltinTests
{
    [TestMethod]
    [DataRow("max", "[3,\"a\",null,true,1,{\"a\":1}]", "{\"a\":1}")]
    [DataRow("max", "[]", "null")]
    [DataRow("[1, nan] | max", "null", "1")]
    [DataRow("max", "{\"a\":1}", ": object ({\"a\":1}) and object ({\"a\":1}) cannot be iterated over")]
    public void Invoke_ArraysAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
