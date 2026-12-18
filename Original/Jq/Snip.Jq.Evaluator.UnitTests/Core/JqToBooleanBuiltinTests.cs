namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>toboolean</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqToBooleanBuiltinTests
{
    [TestMethod]
    [DataRow("[.[] | try toboolean catch .]", "[\"true\",\"false\",true,false,\" true\",\"True\",1,null]", "[true,false,true,false,\"string (\\\" true\\\") cannot be parsed as a boolean\",\"string (\\\"True\\\") cannot be parsed as a boolean\",\"number (1) cannot be parsed as a boolean\",\"null (null) cannot be parsed as a boolean\"]")]
    public void Invoke_BooleansStringsAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
