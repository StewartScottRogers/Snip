namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>keys_unsorted</c>, in insertion order. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqKeysUnsortedBuiltinTests
{
    [TestMethod]
    [DataRow("keys_unsorted", "{\"b\":1,\"a\":2,\"é\":3,\"Z\":4}", "[\"b\",\"a\",\"é\",\"Z\"]")]
    [DataRow("keys_unsorted", "[5,6,7]", "[0,1,2]")]
    [DataRow("keys_unsorted", "null", ": null (null) has no keys")]
    public void Invoke_ObjectsArraysAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
