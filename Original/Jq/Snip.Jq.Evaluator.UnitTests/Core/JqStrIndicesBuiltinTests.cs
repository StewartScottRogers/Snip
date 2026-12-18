namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>_strindices(s)</c>, behind indices, index and rindex on strings. Answers measured from the pinned jq-1.8.2
/// binary (<c>jq -c PROGRAM</c>; an error is what follows <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqStrIndicesBuiltinTests
{
    [TestMethod]
    [DataRow("_strindices(\"a\")", "\"😀a😀a\"", "[1,3]")]
    [DataRow("_strindices(\"😀\")", "\"😀a😀a\"", "[0,2]")]
    [DataRow("_strindices(\"\")", "\"😀a😀a\"", "[]")]
    [DataRow("_strindices(\"aa\")", "\"aaaa\"", "[0,1,2]")]
    [DataRow("_strindices(\"a\")", "1", ": number (1) cannot be searched, as it is not a string")]
    [DataRow("_strindices(1)", "\"a\"", ": number (1) is not a string")]
    public void Invoke_StringAndNeedle_MatchesJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
