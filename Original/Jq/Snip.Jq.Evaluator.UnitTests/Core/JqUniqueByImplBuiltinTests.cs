namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>_unique_by_impl(keys)</c>, behind unique_by. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqUniqueByImplBuiltinTests
{
    [TestMethod]
    [DataRow("_unique_by_impl([1,2,1])", "[1,2,3]", "[1,2]")]
    [DataRow("_unique_by_impl([[2],[1],[2]])", "[{\"a\":2,\"b\":1},{\"a\":1,\"b\":2},{\"a\":2,\"b\":3}]", "[{\"a\":1,\"b\":2},{\"a\":2,\"b\":1}]")]
    [DataRow("_unique_by_impl(\"x\")", "[1,2,3]", ": array ([1,2,3]) and string (\"x\") cannot be sorted, as they are not both arrays")]
    public void Invoke_ValuesAndKeys_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
