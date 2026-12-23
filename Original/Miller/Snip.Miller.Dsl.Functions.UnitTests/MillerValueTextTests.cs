using static Snip.Miller.Dsl.Functions.BooleanFunctions.BooleanTestValues;

namespace Snip.Miller.Dsl.Functions;

/// <summary>Expected text measured on mlr 6.24.0 by capturing <c>v =~ "(?s)^(.*)$"</c> and printing <c>"\1"</c>.</summary>
[TestClass]
public sealed class MillerValueTextTests
{
    [TestMethod]
    public void Format_Scalar_GivesItsOutputText()
    {
        Assert.AreEqual("true", MillerValueText.Format(MillerValue.True));
        Assert.AreEqual("0x10", MillerValueText.Format(MillerValue.InferFromText("0x10")));
    }

    [TestMethod]
    public void Format_NestedMap_GivesMillersMultiLineJson()
    {
        MillerValue value = Map(("a", Int(1)), ("b", Array(Int(1), Map(("c", MillerValue.FromString("x"))))), ("d", Map()));

        Assert.AreEqual("{\n  \"a\": 1,\n  \"b\": [\n    1,\n    {\n      \"c\": \"x\"\n    }\n  ],\n  \"d\": {}\n}", MillerValueText.Format(value));
    }

    [TestMethod]
    public void Format_ArrayHoldingCollections_GivesOneElementPerLine()
    {
        MillerValue value = Array(Int(1), MillerValue.FromString("s"), Array(Int(2), Int(3)), Map(("k", MillerValue.True)));

        Assert.AreEqual("[\n  1,\n  \"s\",\n  [2, 3],\n  {\n    \"k\": true\n  }\n]", MillerValueText.Format(value));
    }

    [TestMethod]
    public void Format_EmptyCollections_GiveBracesAndBrackets()
    {
        Assert.AreEqual("{}", MillerValueText.Format(Map()));
        Assert.AreEqual("[]", MillerValueText.Format(Array()));
    }

    [TestMethod]
    public void Format_Strings_EscapesAsMillersJsonDoes()
    {
        MillerValue value = Map(
            ("a", MillerValue.FromString("x\ty\"z\\w")),
            ("b", Array(MillerValue.FromString("p"), MillerValue.Empty, MillerValue.True, MillerValue.InferFromText("1.5"))),
            ("u", MillerValue.FromString("é\u0001\n\r")));

        Assert.AreEqual("{\n  \"a\": \"x\\ty\\\"z\\\\w\",\n  \"b\": [\"p\", \"\", true, 1.5],\n  \"u\": \"é\\u0001\\n\\r\"\n}", MillerValueText.Format(value));
    }

    [TestMethod]
    public void Format_Absent_GivesMillersNameForIt()
    {
        Assert.AreEqual("(absent)", MillerValueText.Format(MillerValue.Absent));
        Assert.AreEqual("(absent)", MillerValueText.ToSortKey(MillerValue.Absent));
    }

    [TestMethod]
    public void Format_ErrorInNestedArray_IsNotQuoted() =>
        Assert.AreEqual(
            "{\n  \"a\": [\n    {},\n    [1, true, (error)]\n  ]\n}",
            MillerValueText.Format(Map(("a", Array(Map(), Array(Int(1), MillerValue.True, MillerValue.Error))))));

    /// <summary>mlr 6.24.0 writes <c>string({"h":0x1F,"p":+31,"d":1.,"x":.5,"m":-0,"b":bytes("abc")})</c> so.</summary>
    [TestMethod]
    public void Format_NumbersAndBytesInMap_AreWrittenAsJsonWritesThem()
    {
        MillerValue value = Map(
            ("h", MillerValue.InferFromText("0x1F")),
            ("p", MillerValue.InferFromText("+31")),
            ("d", MillerValue.InferFromText("1.")),
            ("x", MillerValue.InferFromText(".5")),
            ("m", MillerValue.InferFromText("-0")),
            ("b", MillerValue.FromBytes("abc"u8.ToArray())));

        Assert.AreEqual("{\n  \"h\": 31,\n  \"p\": 31,\n  \"d\": 1,\n  \"x\": 0.5,\n  \"m\": 0,\n  \"b\": \"616263\"\n}", MillerValueText.Format(value));
    }
}
