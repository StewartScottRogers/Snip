namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>implode</c>; out-of-range code points and surrogates become U+FFFD. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqImplodeBuiltinTests
{
    [TestMethod]
    [DataRow("implode", "[65, 233, 128512, -1, 1114112, 55296, 57343, 65.9, 0]", "\"Aé😀\uFFFD\uFFFD\uFFFD\uFFFDA\\u0000\"")]
    [DataRow("implode", "[]", "\"\"")]
    [DataRow("implode", "{\"a\":1}", ": implode input must be an array")]
    [DataRow("implode", "[\"a\"]", ": string (\"a\") can't be imploded, unicode codepoint needs to be numeric")]
    [DataRow("implode", "[null]", ": null (null) can't be imploded, unicode codepoint needs to be numeric")]
    [DataRow("[nan] | implode", "null", ": number (null) can't be imploded, unicode codepoint needs to be numeric")]
    [DataRow("implode", "[\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"]", ": string (\"aaaaaaaaaaaaaaaaaaaaaaaa...\") can't be imploded, unicode codepoint needs to be numeric")]
    public void Invoke_CodePointsAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
