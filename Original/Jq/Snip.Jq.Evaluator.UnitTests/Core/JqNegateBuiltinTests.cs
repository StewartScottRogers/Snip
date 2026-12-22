namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>_negate</c>, the function behind unary minus. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqNegateBuiltinTests
{
    [TestMethod]
    [DataRow("_negate", "5", "-5")]
    [DataRow("_negate", "1.10", "-1.10")]
    [DataRow("_negate", "0", "0")]
    [DataRow("_negate", "null", ": null (null) cannot be negated")]
    public void Invoke_NumbersAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
