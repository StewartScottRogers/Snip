namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>explode</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqExplodeBuiltinTests
{
    [TestMethod]
    [DataRow("explode", "\"aé😀\\u0000\"", "[97,233,128512,0]")]
    [DataRow("explode", "1", ": explode input must be a string")]
    public void Invoke_StringsAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
