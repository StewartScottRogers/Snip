namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>tostring</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqToStringBuiltinTests
{
    [TestMethod]
    [DataRow("[.[]|tostring]", "[1.000,\"a\",{\"b\":[null,true]}]", "[\"1.000\",\"a\",\"{\\\"b\\\":[null,true]}\"]")]
    [DataRow("[nan, infinite] | [.[]|tostring]", "null", "[\"null\",\"1.7976931348623157e+308\"]")]
    public void Invoke_Values_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
