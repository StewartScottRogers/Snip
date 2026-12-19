namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>sort</c>, in jq's order of kinds and values. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqSortBuiltinTests
{
    [TestMethod]
    [DataRow("sort", "[3,\"a\",null,true,false,[1],{\"a\":1},1,{\"a\":0},[0],\"B\"]", "[null,false,true,1,3,\"B\",\"a\",[0],[1],{\"a\":0},{\"a\":1}]")]
    [DataRow("sort", "[]", "[]")]
    [DataRow("[nan, 1, nan, 0] | sort", "null", "[null,null,0,1]")]
    [DataRow("[1, nan] | sort", "null", "[null,1]")]
    [DataRow("sort", "{\"a\":1}", ": object ({\"a\":1}) cannot be sorted, as it is not an array")]
    public void Invoke_ArraysAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
