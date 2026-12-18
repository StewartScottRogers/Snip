namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>tojson</c>, which keeps a literal's digits. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqToJsonBuiltinTests
{
    [TestMethod]
    [DataRow("[tojson, (.[]|tojson)]", "[1.000,\"a\\u0000é\",{\"b\":[null,true]},100000000000000000001]", "[\"[1.000,\\\"a\\\\u0000é\\\",{\\\"b\\\":[null,true]},100000000000000000001]\",\"1.000\",\"\\\"a\\\\u0000é\\\"\",\"{\\\"b\\\":[null,true]}\",\"100000000000000000001\"]")]
    [DataRow("[nan, infinite, -infinite] | tojson", "null", "\"[null,1.7976931348623157e+308,-1.7976931348623157e+308]\"")]
    public void Invoke_Values_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
