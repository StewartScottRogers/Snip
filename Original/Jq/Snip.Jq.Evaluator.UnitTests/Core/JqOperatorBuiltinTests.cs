namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// The functions behind the binary operators, called by name. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqOperatorBuiltinTests
{
    [TestMethod]
    [DataRow("[_plus(1;2), _minus(1;2), _multiply(2;3), _divide(1;2), _mod(5;3), _equal(1;1), _notequal(1;1), _less(1;2), _lesseq(2;2), _greater(1;2), _greatereq(1;2)]", "5", "[3,-1,6,0.5,2,true,false,true,true,false,false]")]
    [DataRow("[nan == nan, nan < nan, nan < 1, 1 < nan, nan > nan, nan >= nan, nan <= nan, nan != nan, ([nan] == [nan]), ([nan] < [nan]), (1 > nan)]", "null", "[false,true,true,false,false,false,true,true,false,true,true]")]
    [DataRow("[_equal(nan; nan), _less(nan; nan)]", "null", "[false,true]")]
    public void Invoke_EachOperator_MatchesJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
