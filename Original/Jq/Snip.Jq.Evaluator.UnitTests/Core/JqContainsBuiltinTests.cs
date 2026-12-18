namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>contains(b)</c>. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqContainsBuiltinTests
{
    [TestMethod]
    [DataRow("[contains(\"bar\"), contains(\"baz\"), contains(\"\")]", "\"foobar\"", "[true,false,true]")]
    [DataRow("contains([[2]])", "[1,[2,3]]", "true")]
    [DataRow("contains([1,1])", "[1,2]", "true")]
    [DataRow("contains([3])", "[1,2]", "false")]
    [DataRow("contains([{}])", "[{\"a\":1},2]", "true")]
    [DataRow("[contains({\"a\":[1]}), contains({\"c\":1}), contains({\"b\":\"x\"})]", "{\"a\":[1,2],\"b\":3}", "[true,false,false]")]
    [DataRow("contains({\"a\":\"o\"})", "{\"a\":\"foo\"}", "true")]
    [DataRow("[contains(\"b\"), contains(\"\\u0000\"), contains(\"a\\u0000c\")]", "\"a\\u0000b\"", "[true,true,false]")]
    [DataRow("[(1|contains(1)), (1|contains(2)), (true|contains(true)), (null|contains(null))]", "null", "[true,false,true,true]")]
    [DataRow("contains(true)", "false", ": boolean (false) and boolean (true) cannot have their containment checked")]
    [DataRow("contains(1)", "\"a\"", ": string (\"a\") and number (1) cannot have their containment checked")]
    [DataRow("contains([1])", "{\"a\":1}", ": object ({\"a\":1}) and array ([1]) cannot have their containment checked")]
    public void Invoke_EachKind_MatchesJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
