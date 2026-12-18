namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>min</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqMinBuiltinTests
{
    [TestMethod]
    [DataRow("min", "[3,\"a\",null,true,1]", "null")]
    [DataRow("min", "[2,1,3]", "1")]
    [DataRow("min", "[]", "null")]
    [DataRow("[nan, 1] | min", "null", "null")]
    [DataRow("min", "null", ": null (null) and null (null) cannot be iterated over")]
    public void Invoke_ArraysAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
