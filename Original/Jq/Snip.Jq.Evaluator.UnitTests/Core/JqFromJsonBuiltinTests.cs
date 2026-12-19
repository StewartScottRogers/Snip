namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>fromjson</c>, with jv_parse_sized's errors. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqFromJsonBuiltinTests
{
    [TestMethod]
    [DataRow("[.[] | fromjson]", "[\"1\", \"[1,2]\", \" {\\\"a\\\" : 1.000 } \", \"nan\", \"NaN\", \"\\\"x\\\"\", \"true\"]", "[1,[1,2],{\"a\":1.000},null,null,\"x\",true]")]
    [DataRow("fromjson", "\"1 2\"", ": Unexpected extra JSON values (while parsing '1 2')")]
    [DataRow("fromjson", "\"[1\"", ": Unfinished JSON term at EOF at line 1, column 2 (while parsing '[1')")]
    [DataRow("fromjson", "\"\"", ": Expected JSON value (while parsing '')")]
    [DataRow("fromjson", "\"   \"", ": Expected JSON value (while parsing '   ')")]
    [DataRow("fromjson", "\"{\\\"a\\\":}\"", ": Unmatched '}' at line 1, column 6 (while parsing '{\"a\":}')")]
    [DataRow("fromjson", "\"tru\"", ": Invalid literal at EOF at line 1, column 3 (while parsing 'tru')")]
    [DataRow("fromjson", "\"a\\u0000b\"", ": Invalid numeric literal at EOF at line 1, column 3 (while parsing 'a')")]
    [DataRow("fromjson", "\"1 [\"", ": Unfinished JSON term at EOF at line 1, column 3 (while parsing '1 [')")]
    [DataRow("fromjson", "1", ": number (1) only strings can be parsed")]
    public void Invoke_TextsAndErrors_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
