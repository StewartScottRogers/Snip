namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>_max_by_impl(keys)</c>, behind max_by: the last of equal greatest keys. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqMaxByImplBuiltinTests
{
    [TestMethod]
    [DataRow("_max_by_impl([1,3,3])", "[1,2,3]", "3")]
    [DataRow("_max_by_impl([[2],[1],[2]])", "[{\"a\":2,\"b\":1},{\"a\":1,\"b\":2},{\"a\":2,\"b\":3}]", "{\"a\":2,\"b\":3}")]
    [DataRow("_max_by_impl(null)", "[1,2,3]", ": array ([1,2,3]) and null (null) cannot be iterated over")]
    public void Invoke_ValuesAndKeys_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
