namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>infinite</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqInfiniteBuiltinTests
{
    [TestMethod]
    [DataRow("infinite, -infinite", "\"x\"", "1.7976931348623157e+308\n-1.7976931348623157e+308")]
    public void Invoke_AnyInput_MatchesJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
