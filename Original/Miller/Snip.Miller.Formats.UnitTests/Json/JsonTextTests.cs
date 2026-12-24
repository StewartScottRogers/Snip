using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>Each expected value was measured with mlr 6.24.0's <c>json-parse</c> and <c>json-stringify</c>.</summary>
[TestClass]
public sealed class JsonTextTests
{
    [TestMethod]
    [DataRow("[1, 2]", "[1, 2]")]
    [DataRow("{\"a\":1,\"a\":2}", "{\"a\": 2}")]
    [DataRow(" 7", "7")]
    [DataRow("1 2", "1")]
    [DataRow("0x1F", "0")]
    [DataRow("nullx", "null")]
    public void Parse_TextThatStartsWithJson_GivesItsFirstValue(string text, string expected)
    {
        MillerValue? value = JsonText.Parse(text, MillerValue.InferFromText);

        Assert.IsNotNull(value);
        Assert.AreEqual(expected, JsonText.Write(value, multiLine: false));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("abc")]
    [DataRow("tru")]
    [DataRow("-")]
    [DataRow(".5")]
    [DataRow("[1,]")]
    [DataRow("{\"a\":1")]
    [DataRow("{1:2}")]
    [DataRow("[0x1F]")]
    public void Parse_TextThatIsNotJson_GivesNothing(string text) => Assert.IsNull(JsonText.Parse(text, MillerValue.InferFromText));

    [TestMethod]
    public void Parse_Number_IsInferredAsAsked()
    {
        MillerValue? value = JsonText.Parse("[10]", MillerValue.FromString);

        Assert.AreEqual(MillerValueKind.String, value?.ArrayValue[0].Kind);
    }

    [TestMethod]
    [DataRow(false, "{\"x\": [1, {\"y\": 2}], \"z\": [3, 4]}")]
    [DataRow(true, "{\n  \"x\": [\n    1,\n    {\n      \"y\": 2\n    }\n  ],\n  \"z\": [3, 4]\n}")]
    public void Write_NestedValue_IsOnOneLineOrStacked(bool multiLine, string expected)
    {
        MillerValue? value = JsonText.Parse("{\"x\":[1,{\"y\":2}],\"z\":[3,4]}", MillerValue.InferFromText);

        Assert.IsNotNull(value);
        Assert.AreEqual(expected, JsonText.Write(value, multiLine));
    }

    [TestMethod]
    public void Write_Bytes_AreQuotedHex() => Assert.AreEqual("\"6162\"", JsonText.Write(MillerValue.FromBytes([0x61, 0x62]), multiLine: false));

    [TestMethod]
    public void Write_InARunWithColours_ColoursKeysAndScalars()
    {
        using MillerRunColours run = MillerRunColours.StartRun();
        run.Colours = new("<n>", "<v>");

        Assert.AreEqual("{<n>\"a\"\u001b[0m: [<v>1\u001b[0m, {}]}", JsonText.Write(JsonText.Parse("{\"a\":[1,{}]}", MillerValue.InferFromText)!, multiLine: false));
        Assert.AreEqual("<v>7\u001b[0m", JsonText.Write(MillerValue.FromInt(7), multiLine: true));
    }
}
