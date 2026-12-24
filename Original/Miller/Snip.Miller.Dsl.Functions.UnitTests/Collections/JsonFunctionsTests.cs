namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

// Expected values measured with mlr 6.24.0: mlr -n put 'end{print json_parse(...)}' and so on.
[TestClass]
public sealed class JsonFunctionsTests
{
    [TestMethod]
    [DataRow("1", "1")]
    [DataRow("0x1F", "0")]
    [DataRow("01", "0")]
    [DataRow("1.500", "1.500")]
    [DataRow("-0", "-0")]
    [DataRow("1e3", "1e3")]
    [DataRow("1E-2", "1E-2")]
    [DataRow("1e+5", "1e+5")]
    [DataRow("\"abc\"", "abc")]
    [DataRow("true", "true")]
    [DataRow("false", "false")]
    [DataRow("null", "null")]
    [DataRow("1 2", "1")]
    [DataRow("truex", "true")]
    [DataRow("\"a\"z", "a")]
    [DataRow(" [1,2] x", "[1, 2]")]
    [DataRow("[1,{\"a\":null}]", "[1, {\"a\": null}]")]
    [DataRow("{\"a\":[1,\"x\",true,1.5],\"b\":{}}", "{\"a\": [1, \"x\", true, 1.5], \"b\": {}}")]
    [DataRow("{ \"a\" : 1 , \"a\" : 2 }", "{\"a\": 2}")]
    [DataRow("[ ]", "[]")]
    [DataRow("\"\\u00e9\\n\"", "é\n")]
    [DataRow("[\"\\ud83d\\ude00\",\"\\/\"]", "[\"😀\", \"/\"]")]
    [DataRow("\"\\\"\\\\\\b\\f\\r\\t\"", "\"\\\b\f\r\t")]
    public void JsonParse_ValidText_GivesMillersValue(string text, string expected)
    {
        MillerValue result = CollectionsCalls.Call("json_parse", MillerValue.FromString(text));

        Assert.AreEqual(expected, CollectionsCalls.Show(result));
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("   ")]
    [DataRow("[1,2")]
    [DataRow("{\"a\":1")]
    [DataRow("{1:2}")]
    [DataRow("[1,]")]
    [DataRow("{\"a\":1,}")]
    [DataRow("{\"a\":}")]
    [DataRow("{,}")]
    [DataRow("}")]
    [DataRow("[")]
    [DataRow("{\"a\" 1}")]
    [DataRow("[1 2]")]
    [DataRow("1.x")]
    [DataRow("1.")]
    [DataRow("1e")]
    [DataRow("-")]
    [DataRow("nul")]
    [DataRow("\"a\u0001\"")]
    [DataRow("\"abc")]
    [DataRow("\"abc\\")]
    [DataRow("\"\\x\"")]
    [DataRow("\"\\u12\"")]
    [DataRow("\"\\u12g4\"")]
    public void JsonParse_BadText_GivesError(string text)
    {
        MillerValue result = CollectionsCalls.Call("json_parse", MillerValue.FromString(text));

        Assert.AreSame(MillerValue.Error, result);
    }

    [TestMethod]
    public void JsonParse_HundredThousandBracketsNeverClosed_GivesError()
    {
        MillerValue result = CollectionsCalls.Call("json_parse", MillerValue.FromString(new string('[', 100_000)));

        Assert.AreSame(MillerValue.Error, result);
    }

    [TestMethod]
    public void JsonParse_Text_KeepsStringsAndInfersNumbers()
    {
        Assert.AreEqual(MillerValueKind.Int, CollectionsCalls.Json("1").Kind);
        Assert.AreEqual(MillerValueKind.Float, CollectionsCalls.Json("1.5").Kind);
        Assert.AreEqual(MillerValueKind.String, CollectionsCalls.Json("\"123\"").Kind);
        Assert.AreSame(MillerValue.Empty, CollectionsCalls.Json("\"\""));
        Assert.AreSame(MillerValue.Null, CollectionsCalls.Json("null"));
    }

    [TestMethod]
    public void JsonParse_Empty_GivesEmpty()
    {
        MillerValue result = CollectionsCalls.Call("json_parse", MillerValue.Empty);

        Assert.AreSame(MillerValue.Empty, result);
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("absent")]
    [DataRow("true")]
    [DataRow("[1]")]
    public void JsonParse_NotAString_GivesError(string argument)
    {
        string result = CollectionsCalls.Run("json_parse", argument);

        Assert.AreEqual("(error)", result);
    }

    [TestMethod]
    [DataRow("1", "1")]
    [DataRow("1.50", "1.50")]
    [DataRow("1e5", "1e5")]
    [DataRow(".5", "0.5")]
    [DataRow("5.", "5")]
    [DataRow("0x1F", "31")]
    [DataRow("abc", "\"abc\"")]
    [DataRow("", "\"\"")]
    [DataRow("true", "\"true\"")]
    public void JsonStringify_ValueFromText_GivesMillersText(string text, string expected)
    {
        MillerValue result = CollectionsCalls.Call("json_stringify", MillerValue.InferFromText(text));

        Assert.AreEqual(expected, result.OutputText);
    }

    [TestMethod]
    [DataRow(3.5, "3.5")]
    [DataRow(-0.0, "-0")]
    [DataRow(1.0 / 3, "0.3333333333333333")]
    [DataRow(1e20, "100000000000000000000")]
    [DataRow(double.PositiveInfinity, "+Inf")]
    [DataRow(double.NegativeInfinity, "-Inf")]
    public void JsonStringify_ComputedFloat_GivesMillersText(double value, string expected)
    {
        MillerValue result = CollectionsCalls.Call("json_stringify", MillerValue.FromFloat(value));

        Assert.AreEqual(expected, result.OutputText);
    }

    [TestMethod]
    [DataRow("a\"b\\c\td", "\"a\\\"b\\\\c\\td\"")]
    [DataRow("é\u0001", "\"é\\u0001\"")]
    [DataRow("\b\f\n\r", "\"\\b\\f\\n\\r\"")]
    public void JsonStringify_String_EscapesAsMillerDoes(string text, string expected)
    {
        MillerValue result = CollectionsCalls.Call("json_stringify", MillerValue.FromString(text));

        Assert.AreEqual(expected, result.OutputText);
    }

    [TestMethod]
    [DataRow("true", "true")]
    [DataRow("null", "null")]
    [DataRow("[null]", "[null]")]
    [DataRow("[1,[2,{\"a\":\"b\"}],{}]", "[1, [2, {\"a\": \"b\"}], {}]")]
    [DataRow("{\"a\":[1,2],\"b\":{\"c\":{}},\"d\":[]}", "{\"a\": [1, 2], \"b\": {\"c\": {}}, \"d\": []}")]
    [DataRow("{\"a\":[1,2],\"b\":{\"c\":{}},\"d\":[]}|true", "{\n  \"a\": [1, 2],\n  \"b\": {\n    \"c\": {}\n  },\n  \"d\": []\n}")]
    [DataRow("[1,[2,{\"a\":\"b\"}],[]]|true", "[\n  1,\n  [\n    2,\n    {\n      \"a\": \"b\"\n    }\n  ],\n  []\n]")]
    [DataRow("[1,{}]|true", "[\n  1,\n  {}\n]")]
    [DataRow("{\"a\":[1,[2]]}|true", "{\n  \"a\": [\n    1,\n    [2]\n  ]\n}")]
    [DataRow("[1,2]|true", "[1, 2]")]
    [DataRow("{}|true", "{}")]
    [DataRow("[]|true", "[]")]
    [DataRow("1|true", "1")]
    [DataRow("1|false", "1")]
    [DataRow("error", "(error)")]
    [DataRow("1|\"true\"", "(error)")]
    [DataRow("1|1", "(error)")]
    [DataRow("{\"a\":1}|absent", "(error)")]
    [DataRow("absent", "(error)")]
    public void JsonStringify_Value_GivesMillersText(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("json_stringify", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void JsonStringify_ErrorValue_IsTheStringError()
    {
        MillerValue result = CollectionsCalls.Call("json_stringify", MillerValue.Error);

        Assert.AreEqual(MillerValueKind.String, result.Kind);
    }

    [TestMethod]
    public void JsonStringify_AbsentInsideArray_GivesError()
    {
        MillerValue result = CollectionsCalls.Call("json_stringify", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.Absent]));

        Assert.AreSame(MillerValue.Error, result);
    }

    [TestMethod]
    public void JsonStringify_AbsentInsideMap_GivesError()
    {
        MillerMap map = new();
        map.Put("a", MillerValue.Absent);

        MillerValue result = CollectionsCalls.Call("json_stringify", MillerValue.FromMap(map));

        Assert.AreSame(MillerValue.Error, result);
    }

    [TestMethod]
    public void JsonStringify_InARunWithColours_ColoursKeysAndScalars()
    {
        MillerValue value = CollectionsCalls.Call("json_parse", MillerValue.FromString("{\"a\":[1,{}]}"));
        using MillerRunColours run = MillerRunColours.StartRun();
        run.Colours = new("<n>", "<v>");

        Assert.AreEqual("{<n>\"a\"\u001b[0m: [<v>1\u001b[0m, {}]}", CollectionsCalls.Call("json_stringify", value).OutputText);
        Assert.AreEqual("<v>\"x\"\u001b[0m", CollectionsCalls.Call("json_stringify", MillerValue.FromString("x")).OutputText);
    }
}
