namespace Snip.Jq.Json.Reading;

/// <summary>Whole values and parse errors, as measured from jq-1.8.2 (<c>jq -c .</c>, Documentation/Product/Upstreams/Jq.md).</summary>
[TestClass]
public sealed class JqJsonParserTests
{
    [TestMethod]
    public void Next_WhenCancelled_Stops()
    {
        JqJsonParser parser = new(JqParserOptions.None, new CancellationToken(canceled: true));
        parser.SetBuffer("[1]"u8.ToArray(), isPartial: false);

        Assert.ThrowsExactly<OperationCanceledException>(() => parser.Next());
    }

    [TestMethod]
    [DataRow("1 2", "1|2")]
    [DataRow("true false", "true|false")]
    [DataRow("\"a\"1", "\"a\"|1")]
    [DataRow("1\"a\"", "1|\"a\"")]
    [DataRow("[1]2", "[1]|2")]
    [DataRow("null [] {} [[]]", "null|[]|{}|[[]]")]
    [DataRow("{\"a\":1,\"b\":2,\"a\":3}", "{\"a\":3,\"b\":2}")]
    [DataRow("{\"a\":[1,{\"b\":null}],\"c\":\"x\"}", "{\"a\":[1,{\"b\":null}],\"c\":\"x\"}")]
    [DataRow("", "")]
    [DataRow(" \t\r\n ", "")]
    [DataRow("\u00ef\u00bb\u00bf1", "1")]
    [DataRow("100000000000000000001 1.000 1e1000 0.1", "100000000000000000001|1.000|1E+1000|0.1")]
    [DataRow("1.5e3 -0 -0.0 1E2 100e-2", "1.5E+3|-0|-0.0|1E+2|1.00")]
    [DataRow("1e1000 -1e1000 1e-1000 123456789012345678901234567890", "1E+1000|-1E+1000|1E-1000|123456789012345678901234567890")]
    [DataRow("01 1. .5 +1 -0e0", "1|1|0.5|1|-0")]
    [DataRow("0.0000001 0.000001 0e5 0E-3 1.23E-7 00012.50 1e+5 12345e-10 1e-1000000000", "1E-7|0.000001|0E+5|0.000|1.23E-7|12.50|1E+5|0.0000012345|1E-1000000000")]
    public void Next_WholeValues_GivesTheValuesJqReads(string input, string expected)
    {
        string values = JqTestText.ReadAll(input, JqParserOptions.None);

        Assert.AreEqual(expected, values);
    }

    [TestMethod]
    [DataRow("1 {", "1|error: Unfinished JSON term at EOF at line 1, column 3")]
    [DataRow("{", "error: Unfinished JSON term at EOF at line 1, column 1")]
    [DataRow("[1,", "error: Unfinished JSON term at EOF at line 1, column 3")]
    [DataRow("{\"a\"", "error: Unfinished JSON term at EOF at line 1, column 4")]
    [DataRow("{\"a\":", "error: Unfinished JSON term at EOF at line 1, column 5")]
    [DataRow("[[[", "error: Unfinished JSON term at EOF at line 1, column 3")]
    [DataRow("\"abc", "error: Unfinished string at EOF at line 1, column 4")]
    [DataRow("\"a\\", "error: Unfinished string at EOF at line 1, column 3")]
    [DataRow("\"\u00c3\u00a9x", "error: Unfinished string at EOF at line 1, column 4")]
    [DataRow("tru", "error: Invalid literal at EOF at line 1, column 3")]
    [DataRow("nul", "error: Invalid literal at EOF at line 1, column 3")]
    [DataRow("truex", "error: Invalid literal at EOF at line 1, column 5")]
    [DataRow("fals", "error: Invalid literal at EOF at line 1, column 4")]
    [DataRow("'a'", "error: Invalid string literal; expected \", but got ' at EOF at line 1, column 3")]
    [DataRow("[1 2]", "error: Expected separator between values at line 1, column 5")]
    [DataRow("{\"a\" 1}", "error: Expected separator between values at line 1, column 7")]
    [DataRow("{\"a\":1 \"b\":2}", "error: Expected separator between values at line 1, column 10")]
    [DataRow("[1 [2]]", "error: Expected separator between values at line 1, column 4")]
    [DataRow("{\"a\":1 {", "error: Expected separator between values at line 1, column 8")]
    [DataRow("{1:2}", "error: Object keys must be strings at line 1, column 3")]
    [DataRow("{\"a\":1,}", "error: Expected another key-value pair at line 1, column 8")]
    [DataRow("[1,]", "error: Expected another array element at line 1, column 4")]
    [DataRow("[1,\n2,\n]", "error: Expected another array element at line 3, column 1")]
    [DataRow("]", "error: Unmatched ']' at line 1, column 1")]
    [DataRow("}", "error: Unmatched '}' at line 1, column 1")]
    [DataRow("[}", "error: Unmatched '}' at line 1, column 2")]
    [DataRow("{]", "error: Unmatched ']' at line 1, column 2")]
    [DataRow("{\"a\":1]", "error: Unmatched ']' at line 1, column 7")]
    [DataRow("{\"a\":1}}", "{\"a\":1}|error: Unmatched '}' at line 1, column 8")]
    [DataRow("[1}", "error: Objects must consist of key:value pairs at line 1, column 3")]
    [DataRow("{\"a\":[1}", "error: Objects must consist of key:value pairs at line 1, column 8")]
    [DataRow("{\"a\",\"b\"}", "error: Objects must consist of key:value pairs at line 1, column 5")]
    [DataRow(",", "error: Expected value before ',' at line 1, column 1")]
    [DataRow("1,2", "error: Expected value before ',' at line 1, column 2")]
    [DataRow("{,}", "error: Expected value before ',' at line 1, column 2")]
    [DataRow("[,1]", "error: Expected value before ',' at line 1, column 2")]
    [DataRow(":", "error: Expected string key before ':' at line 1, column 1")]
    [DataRow("{\"a\"::1}", "error: Expected string key before ':' at line 1, column 6")]
    [DataRow("\"a\":1", "\"a\"|error: Expected string key before ':' at line 1, column 4")]
    [DataRow("[1:2]", "error: ':' not as part of an object at line 1, column 3")]
    [DataRow("\"\\q\"", "error: Invalid escape at line 1, column 4")]
    [DataRow("\"\\u12\"", "error: Invalid \\uXXXX escape at line 1, column 6")]
    [DataRow("\"\\u12G4\"", "error: Invalid characters in \\uXXXX escape at line 1, column 8")]
    [DataRow("\"\\ud800\"", "error: Invalid \\uXXXX\\uXXXX surrogate pair escape at line 1, column 8")]
    [DataRow("\"\\udc00\" \"\\ud800\\u0041\"", "\"\uFFFD\"|error: Invalid \\uXXXX\\uXXXX surrogate pair escape at line 1, column 23")]
    [DataRow("\"a\tb\"", "error: Invalid string: control characters from U+0000 through U+001F must be escaped at line 1, column 5")]
    [DataRow("\"a\u001eb\"", "error: Invalid string: control characters from U+0000 through U+001F must be escaped at line 1, column 5")]
    [DataRow("-", "error: Invalid numeric literal at EOF at line 1, column 1")]
    [DataRow("1e", "error: Invalid numeric literal at EOF at line 1, column 2")]
    [DataRow("1x", "error: Invalid numeric literal at EOF at line 1, column 2")]
    [DataRow("1e5e", "error: Invalid numeric literal at EOF at line 1, column 4")]
    [DataRow("nan123", "error: Invalid numeric literal at EOF at line 1, column 6")]
    [DataRow("NaN12", "error: Invalid numeric literal at EOF at line 1, column 5")]
    [DataRow("1.2.3", "error: Invalid numeric literal at EOF at line 1, column 5")]
    [DataRow("0x10", "error: Invalid numeric literal at EOF at line 1, column 4")]
    [DataRow("1_0", "error: Invalid numeric literal at EOF at line 1, column 3")]
    [DataRow("\u0001", "error: Invalid numeric literal at EOF at line 1, column 1")]
    [DataRow("$", "error: Invalid numeric literal at EOF at line 1, column 1")]
    [DataRow("\u00c3\u00a9 1 x", "error: Invalid numeric literal at line 1, column 3")]
    [DataRow("1\n  [", "1|error: Unfinished JSON term at EOF at line 2, column 3")]
    [DataRow("1\r\n{", "1|error: Unfinished JSON term at EOF at line 2, column 1")]
    [DataRow("\u00ef\u00bb1", "error: Malformed BOM")]
    public void Next_MalformedText_GivesJqsParseError(string input, string expected)
    {
        string values = JqTestText.ReadAll(input, JqParserOptions.None);

        Assert.AreEqual(expected, values);
    }

    [TestMethod]
    public void Next_DeeperThanTenThousandArrays_GivesTheDepthLimitError()
    {
        string tooDeep = JqTestText.ReadAll(new string('[', 10001), JqParserOptions.None);
        string deepest = JqTestText.ReadAll(new string('[', 10000), JqParserOptions.None);

        Assert.AreEqual("error: Exceeds depth limit for parsing at line 1, column 10001", tooDeep);
        Assert.AreEqual("error: Unfinished JSON term at EOF at line 1, column 10000", deepest);
    }

    [TestMethod]
    public void Next_Escapes_DecodesThemAsJqDoes()
    {
        string values = JqTestText.ReadAll("\"\\u00e9\\ud83d\\ude00\\n\\t\\\"\\\\\\/\\b\\f\\r\\u0000\\u00E9\" \"\\udc00x\" \"\u00ff\"", JqParserOptions.None);

        Assert.AreEqual("\"\u00e9\U0001F600\n\t\"\\/\b\f\r\0\u00e9\"|\"\uFFFDx\"|\"\uFFFD\"", values);
    }

    [TestMethod]
    public void Next_ValueSplitAcrossBuffers_ReadsItWhole()
    {
        JqJsonParser parser = new(JqParserOptions.None);
        parser.SetBuffer("[1,"u8.ToArray(), isPartial: true);

        JqReadResult first = parser.Next();
        parser.SetBuffer("2]"u8.ToArray(), isPartial: false);
        JqReadResult second = parser.Next();
        JqReadResult third = parser.Next();
        JqReadResult fourth = parser.Next();

        Assert.AreEqual(JqReadOutcome.NeedInput, first.Outcome);
        Assert.AreEqual("[1,2]", JqTestText.Render(second.Value!));
        Assert.AreEqual(JqReadOutcome.End, third.Outcome);
        Assert.AreEqual(JqReadOutcome.End, fourth.Outcome);
    }

    [TestMethod]
    public void Next_NoBufferYet_NeedsInput()
    {
        JqJsonParser parser = new(JqParserOptions.None);

        JqReadResult result = parser.Next();

        Assert.AreEqual(JqReadOutcome.NeedInput, result.Outcome);
        Assert.AreEqual(0, parser.Remaining);
    }

    [TestMethod]
    public void Next_AfterAnError_DropsTheRestOfTheBufferAndReadsTheNextOne()
    {
        JqJsonParser parser = new(JqParserOptions.None);
        parser.SetBuffer("] 1"u8.ToArray(), isPartial: true);

        JqReadResult error = parser.Next();
        JqReadResult waiting = parser.Next();
        parser.SetBuffer("2"u8.ToArray(), isPartial: false);
        JqReadResult value = parser.Next();

        Assert.AreEqual("Unmatched ']' at line 1, column 1", error.ErrorMessage);
        Assert.AreEqual(JqReadOutcome.NeedInput, waiting.Outcome);
        Assert.AreEqual("2", JqTestText.Render(value.Value!));
    }

    [TestMethod]
    public void Next_ByteOrderMarkSplitAcrossBuffers_SkipsIt()
    {
        JqJsonParser parser = new(JqParserOptions.None);
        parser.SetBuffer(new byte[] { 0xEF }, isPartial: true);

        JqReadResult first = parser.Next();
        parser.SetBuffer(new byte[] { 0xBB, 0xBF, (byte)'7' }, isPartial: false);
        JqReadResult second = parser.Next();

        Assert.AreEqual(JqReadOutcome.NeedInput, first.Outcome);
        Assert.AreEqual("7", JqTestText.Render(second.Value!));
    }
}
