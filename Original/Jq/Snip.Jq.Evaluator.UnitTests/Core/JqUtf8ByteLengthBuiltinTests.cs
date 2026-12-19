namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>utf8bytelength</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqUtf8ByteLengthBuiltinTests
{
    [TestMethod]
    [DataRow("utf8bytelength", "\"aé😀\"", "7")]
    [DataRow("utf8bytelength", "[1]", ": array ([1]) only strings have UTF-8 byte length")]
    [DataRow("utf8bytelength", "{\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\":1}", ": object ({\"aaaaaaaaaaaaaaaaaaaaaaa...}) only strings have UTF-8 byte length")]
    public void Invoke_StringsAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
