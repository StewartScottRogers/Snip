namespace Snip.Gdu.Report.Json;

/// <summary>The JSON syntax errors gdu 6.0.0 printed after <c>reading analysis: </c>, as measured with <c>-f</c>, and the values the parser reads.</summary>
[TestClass]
public sealed class GoJsonParserTests
{
    [TestMethod]
    [DataRow("[1,]", "invalid character ']' looking for beginning of value")]
    [DataRow("{\"name\" \"r\"}", "invalid character '\"' after object key")]
    [DataRow("{\"name\":\"r\"  x}", "invalid character 'x' after object key:value pair")]
    [DataRow("[{} x]", "invalid character 'x' after array element")]
    [DataRow("[1 2]", "invalid character '2' after array element")]
    [DataRow("[01]", "invalid character '1' after array element")]
    [DataRow("{\"a\":tru}", "invalid character '}' in literal true (expecting 'e')")]
    [DataRow("[tx]", "invalid character 'x' in literal true (expecting 'r')")]
    [DataRow("[nul]", "invalid character ']' in literal null (expecting 'l')")]
    [DataRow("[fa]", "invalid character ']' in literal false (expecting 'l')")]
    [DataRow("[-x]", "invalid character 'x' in numeric literal")]
    [DataRow("[-]", "invalid character ']' in numeric literal")]
    [DataRow("[1.x]", "invalid character 'x' in numeric literal")]
    [DataRow("[1ex]", "invalid character 'x' in numeric literal")]
    [DataRow("[1e+]", "invalid character ']' in numeric literal")]
    [DataRow("\"a\\qb\"", "invalid escape sequence `\\q` in string")]
    [DataRow("\"\\u12x4\"", "invalid escape sequence `\\u12x4` in string")]
    [DataRow("{,}", "invalid character ',' looking for beginning of object key string")]
    [DataRow("{\"a\":1,}", "invalid character '}' looking for beginning of object key string")]
    [DataRow("{'a'}", "invalid character '\\'' looking for beginning of object key string")]
    [DataRow("[\\]", "invalid character '\\\\' looking for beginning of value")]
    [DataRow("[\"a\u0001b\"]", "invalid character '\\x01' in string")]
    [DataRow("[\"a\tb\"]", "invalid character '\\t' in string")]
    [DataRow("  ", "unexpected end of JSON input")]
    [DataRow("[1", "unexpected end of JSON input")]
    [DataRow("[1.", "unexpected end of JSON input")]
    [DataRow("\"\\u12", "unexpected end of JSON input")]
    [DataRow("{\"a\"", "unexpected end of JSON input")]
    [DataRow("[1] x", "unexpected data after top level JSON value")]
    [DataRow("01", "unexpected data after top level JSON value")]
    public void Parse_Malformed_GivesGosMessage(string json, string message)
    {
        GoJsonException failure = Assert.ThrowsExactly<GoJsonException>(() => GoJsonParser.Parse(json));

        Assert.AreEqual(message, failure.Message);
    }

    // Measured on gdu 6.0.0: 10000 open arrays or objects are read, and the 10001st is refused before anything after it is.
    [TestMethod]
    [DataRow("[", 10000, "", "unexpected end of JSON input")]
    [DataRow("[", 10000, "[]", "exceeded max depth")]
    [DataRow("[", 20000, "x", "exceeded max depth")]
    [DataRow("{\"a\":", 10000, "", "unexpected end of JSON input")]
    [DataRow("{\"a\":", 10001, "", "exceeded max depth")]
    [DataRow("[x", 20000, "", "invalid character 'x' looking for beginning of value")]
    public void Parse_NestedToTheLimitOrDeeper_GivesGosMessage(string opening, int count, string after, string message)
    {
        string json = string.Concat(Enumerable.Repeat(opening, count)) + after;

        GoJsonException failure = Assert.ThrowsExactly<GoJsonException>(() => GoJsonParser.Parse(json));

        Assert.AreEqual(message, failure.Message);
    }

    [TestMethod]
    public void Parse_NestedToTheLimit_ReadsEveryLevelOnASmallStack()
    {
        string json = new string('[', GoJsonParser.DeepestNesting) + new string(']', GoJsonParser.DeepestNesting);
        object? value = null;

        SmallStack.Run(() => value = GoJsonParser.Parse(json));

        int levels = 1;
        while (value is List<object?> { Count: 1 } array)
        {
            levels++;
            value = array[0];
        }

        Assert.AreEqual(GoJsonParser.DeepestNesting, levels);
    }

    [TestMethod]
    public void Parse_Document_ReadsEveryKindOfValue()
    {
        object? value = GoJsonParser.Parse(" {\"a\" : [ true , false , null , -0.5e+3 , 12E-1 , 0 , \"\\\"\\\\\\/\\b\\f\\n\\r\\t\\u00e9\\ud83d\\ude00\" ] , \"a\":{} , \"b\":[]}\r\n");

        Dictionary<string, object?> map = (Dictionary<string, object?>)value!;
        Assert.AreEqual(2, map.Count);
        Assert.AreEqual(0, ((Dictionary<string, object?>)map["a"]!).Count);
        Assert.AreEqual(0, ((List<object?>)map["b"]!).Count);
    }

    [TestMethod]
    public void Parse_Values_KeepsLiteralsAndDecodesEscapes()
    {
        List<object?> values = (List<object?>)GoJsonParser.Parse("[true,false,null,-0.5e+3,12E-1,0,\"\\\"\\\\\\/\\b\\f\\n\\r\\t\\u00e9\\ud83d\\ude00\"]")!;

        Assert.AreEqual(true, values[0]);
        Assert.AreEqual(false, values[1]);
        Assert.IsNull(values[2]);
        Assert.AreEqual(new GoJsonNumber("-0.5e+3"), values[3]);
        Assert.AreEqual(new GoJsonNumber("12E-1"), values[4]);
        Assert.AreEqual(new GoJsonNumber("0"), values[5]);
        Assert.AreEqual("\"\\/\b\f\n\r\té\U0001F600", values[6]);
    }

    [TestMethod]
    [DataRow("\"\\ud800x\"", "\uFFFDx")]
    [DataRow("\"\\udc00\"", "\uFFFD")]
    [DataRow("\"\\ud800\\u0041\"", "\uFFFDA")]
    [DataRow("\"\\ud800\\u00zz\"", null)]
    [DataRow("\"\\ud800\\\"\"", "\uFFFD\"")]
    [DataRow("\"\\ud800\"", "\uFFFD")]
    public void Parse_LoneSurrogateEscape_ReadsAsReplacementCharacter(string json, string? expected)
    {
        if (expected is null)
        {
            Assert.ThrowsExactly<GoJsonException>(() => GoJsonParser.Parse(json));
            return;
        }

        Assert.AreEqual(expected, GoJsonParser.Parse(json));
    }

    [TestMethod]
    public void Parse_DuplicateKeys_KeepsTheLast()
    {
        Dictionary<string, object?> map = (Dictionary<string, object?>)GoJsonParser.Parse("{\"name\":\"r\",\"name\":\"s\"}")!;

        Assert.AreEqual("s", map["name"]);
    }

    [TestMethod]
    public void Parse_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => GoJsonParser.Parse(null!));

    [TestMethod]
    public void Exception_Constructors_KeepMessageAndCause()
    {
        InvalidOperationException cause = new();

        Assert.AreEqual((string?)null, new GoJsonException().InnerException?.Message);
        Assert.AreSame(cause, new GoJsonException("m", cause).InnerException);
    }
}
