namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>_min_by_impl(keys)</c>, behind min_by: the first of equal least keys. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqMinByImplBuiltinTests
{
    [TestMethod]
    [DataRow("_min_by_impl([3,1,1])", "[1,2,3]", "2")]
    [DataRow("_min_by_impl([[2],[1],[2]])", "[{\"a\":2,\"b\":1},{\"a\":1,\"b\":2},{\"a\":2,\"b\":3}]", "{\"a\":1,\"b\":2}")]
    [DataRow("_min_by_impl([1])", "[1,2,3]", ": array ([1,2,3]) and array ([1]) have wrong length")]
    [DataRow("_min_by_impl([1])", "{\"a\":1}", ": object ({\"a\":1}) and array ([1]) cannot be iterated over")]
    public void Invoke_ValuesAndKeys_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
