namespace Snip.Jq.Json.Reading;

/// <summary><c>--stream</c> events and <c>--stream-errors</c>, as measured from jq-1.8.2 (<c>jq -c --stream .</c>).</summary>
[TestClass]
public sealed class JqJsonParserStreamTests
{
    [TestMethod]
    [DataRow("{\"a\":[1,2]}", "[[\"a\",0],1]|[[\"a\",1],2]|[[\"a\",1]]|[[\"a\"]]")]
    [DataRow("1 [] {} \"x\"", "[[],1]|[[],[]]|[[],{}]|[[],\"x\"]")]
    [DataRow("1 2", "[[],1]|[[],2]")]
    [DataRow("[[]]", "[[0],[]]|[[0]]")]
    [DataRow("{\"a\":{}}", "[[\"a\"],{}]|[[\"a\"]]")]
    [DataRow("[1,[2,3]]", "[[0],1]|[[1,0],2]|[[1,1],3]|[[1,1]]|[[1]]")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}", "[[\"a\"],1]|[[\"b\",\"c\"],2]|[[\"b\",\"c\"]]|[[\"b\"]]")]
    [DataRow("{\"a\":[]} [{}] {\"a\":1,\"b\":[]}", "[[\"a\"],[]]|[[\"a\"]]|[[0],{}]|[[0]]|[[\"a\"],1]|[[\"b\"],[]]|[[\"b\"]]")]
    [DataRow("[1,{\"a\":2}]", "[[0],1]|[[1,\"a\"],2]|[[1,\"a\"]]|[[1]]")]
    [DataRow("{\"a\":[1,2],\"b\":3}", "[[\"a\",0],1]|[[\"a\",1],2]|[[\"a\",1]]|[[\"b\"],3]|[[\"b\"]]")]
    public void Next_Stream_GivesTheEventsJqReads(string input, string expected)
    {
        string events = JqTestText.ReadAll(input, JqParserOptions.Stream);

        Assert.AreEqual(expected, events);
    }

    [TestMethod]
    [DataRow("[1,", "[[0],1]|error: Unfinished JSON term at EOF at line 1, column 3")]
    [DataRow("{\"a\":1", "error: Unfinished JSON term at EOF at line 1, column 6")]
    [DataRow("[1,2", "[[0],1]|error: Unfinished JSON term at EOF at line 1, column 4")]
    [DataRow("[{\"a\":1},", "[[0,\"a\"],1]|[[0,\"a\"]]|error: Unfinished JSON term at EOF at line 1, column 9")]
    [DataRow("[1 2]", "error: Expected separator between values at line 1, column 5")]
    [DataRow("{\"a\" \"b\"}", "error: Expected separator between values at line 1, column 8")]
    [DataRow("[1 [", "error: Expected a separator between values at line 1, column 4")]
    [DataRow("{\"a\":1 {", "error: Expected a separator between values at line 1, column 8")]
    [DataRow("{[\"a\"]}", "error: Expected string key after '{', not '[' at line 1, column 2")]
    [DataRow("{{", "error: Expected string key after '{', not '{' at line 1, column 2")]
    [DataRow("{\"a\":1,[2]}", "[[\"a\"],1]|error: Expected string key after ',' in object, not '[' at line 1, column 8")]
    [DataRow("{\"a\":1,{", "[[\"a\"],1]|error: Expected string key after ',' in object, not '{' at line 1, column 8")]
    [DataRow("]", "error: Unmatched ']' at the top-level at line 1, column 1")]
    [DataRow("[1]]", "[[0],1]|[[0]]|error: Unmatched ']' at the top-level at line 1, column 4")]
    [DataRow("}", "error: Unmatched '}' at the top-level at line 1, column 1")]
    [DataRow("[1}", "error: Unmatched '}' in the middle of an array at line 1, column 3")]
    [DataRow("{\"a\":[}", "error: Unmatched '}' in the middle of an array at line 1, column 7")]
    [DataRow("{\"a\":1]", "error: Unmatched ']' in the middle of an object at line 1, column 7")]
    [DataRow("[{]", "error: Unmatched ']' in the middle of an object at line 1, column 3")]
    [DataRow("{\"a\":}", "error: Missing value in key:value pair at line 1, column 6")]
    [DataRow("{\"a\":1,}", "[[\"a\"],1]|error: Expected another key:value pair at line 1, column 8")]
    [DataRow("[1,,]", "[[0],1]|error: Expected value before ',' at line 1, column 4")]
    [DataRow(",", "error: Expected value before ',' at line 1, column 1")]
    [DataRow("1,", "error: Expected value before ',' at line 1, column 2")]
    [DataRow("{1:2}", "error: Object keys must be strings at line 1, column 3")]
    [DataRow("{\"a\"}", "error: Objects must consist of key:value pairs at line 1, column 5")]
    [DataRow("{\"a\",", "error: Objects must consist of key:value pairs at line 1, column 5")]
    [DataRow("[1,]", "[[0],1]|error: Expected another array element at line 1, column 4")]
    [DataRow("{\"a\":1,\"b\"}", "[[\"a\"],1]|error: Objects must consist of key:value pairs at line 1, column 11")]
    [DataRow("{\"a\"::1}", "error: Expected string key before ':' at line 1, column 6")]
    [DataRow("{:", "error: Expected string key before ':' at line 1, column 2")]
    [DataRow("[:]", "error: ':' not as part of an object at line 1, column 2")]
    [DataRow(":", "error: ':' not as part of an object at line 1, column 1")]
    public void Next_StreamMalformedText_GivesJqsParseError(string input, string expected)
    {
        string events = JqTestText.ReadAll(input, JqParserOptions.Stream);

        Assert.AreEqual(expected, events);
    }

    [TestMethod]
    [DataRow("[1,", "[[0],1]|[\"Unfinished JSON term at EOF at line 1, column 3\",[1]]")]
    [DataRow("{\"a\":1", "[\"Unfinished JSON term at EOF at line 1, column 6\",[\"a\"]]")]
    [DataRow("{[\"a\"]}", "[\"Expected string key after '{', not '[' at line 1, column 2\",[null]]")]
    [DataRow("]", "[\"Unmatched ']' at the top-level at line 1, column 1\",[]]")]
    [DataRow("{\"a\":1,}", "[[\"a\"],1]|[\"Expected another key:value pair at line 1, column 8\",[null]]")]
    [DataRow("[{\"a\":1},", "[[0,\"a\"],1]|[[0,\"a\"]]|[\"Unfinished JSON term at EOF at line 1, column 9\",[1]]")]
    [DataRow("{\"a\":[1,2]}", "[[\"a\",0],1]|[[\"a\",1],2]|[[\"a\",1]]|[[\"a\"]]")]
    public void Next_StreamErrors_GivesTheErrorAsMessageAndPath(string input, string expected)
    {
        string events = JqTestText.ReadAll(input, JqParserOptions.Stream | JqParserOptions.StreamErrors);

        Assert.AreEqual(expected, events);
    }

    [TestMethod]
    public void Next_StreamErrorsWithoutStream_IsIgnored()
    {
        string values = JqTestText.ReadAll("[1,", JqParserOptions.StreamErrors);

        Assert.AreEqual("error: Unfinished JSON term at EOF at line 1, column 3", values);
    }
}
