namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>length</c> on each kind of value. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqLengthBuiltinTests
{
    [TestMethod]
    [DataRow("[.[]|length]", "[[1,2],{\"a\":1,\"b\":2},\"aé😀\",-5,null,1.5]", "[2,2,3,5,0,1.5]")]
    [DataRow("length", "-0", "0")]
    [DataRow("length", "-1.000", "1.000")]
    [DataRow("length", "-100000000000000000001", "100000000000000000001")]
    [DataRow("length", "100000000000000000001", "100000000000000000001")]
    [DataRow("-.|length", "1.5", "1.5")]
    [DataRow(". + 0 | length", "-1.50", "1.5")]
    [DataRow("length", "true", ": boolean (true) has no length")]
    [DataRow("length", "false", ": boolean (false) has no length")]
    public void Invoke_EachKindOfInput_MatchesJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
