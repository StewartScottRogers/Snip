using static Snip.Miller.Dsl.Functions.BooleanFunctions.BooleanTestValues;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Expected text measured on mlr 6.24.0 by capturing <c>v =~ "(?s)^(.*)$"</c> and printing <c>"\1"</c>.</summary>
[TestClass]
public sealed class MillerValueTextTests
{
    [TestMethod]
    public void Of_Scalar_GivesItsOutputText()
    {
        Assert.AreEqual("true", MillerValueText.Of(MillerValue.True));
        Assert.AreEqual("0x10", MillerValueText.Of(MillerValue.InferFromText("0x10")));
    }

    [TestMethod]
    public void Of_NestedMap_GivesMillersMultiLineJson()
    {
        MillerValue value = Map(("a", Int(1)), ("b", Array(Int(1), Map(("c", MillerValue.FromString("x"))))), ("d", Map()));

        Assert.AreEqual("{\n  \"a\": 1,\n  \"b\": [\n    1,\n    {\n      \"c\": \"x\"\n    }\n  ],\n  \"d\": {}\n}", MillerValueText.Of(value));
    }

    [TestMethod]
    public void Of_ArrayHoldingCollections_GivesOneElementPerLine()
    {
        MillerValue value = Array(Int(1), MillerValue.FromString("s"), Array(Int(2), Int(3)), Map(("k", MillerValue.True)));

        Assert.AreEqual("[\n  1,\n  \"s\",\n  [2, 3],\n  {\n    \"k\": true\n  }\n]", MillerValueText.Of(value));
    }

    [TestMethod]
    public void Of_EmptyCollections_GiveBracesAndBrackets()
    {
        Assert.AreEqual("{}", MillerValueText.Of(Map()));
        Assert.AreEqual("[]", MillerValueText.Of(Array()));
    }

    [TestMethod]
    public void Of_Strings_EscapesAsMillersJsonDoes()
    {
        MillerValue value = Map(
            ("a", MillerValue.FromString("x\ty\"z\\w")),
            ("b", Array(MillerValue.FromString("p"), MillerValue.Empty, MillerValue.True, MillerValue.InferFromText("1.5"))),
            ("u", MillerValue.FromString("é\u0001\n\r")));

        Assert.AreEqual("{\n  \"a\": \"x\\ty\\\"z\\\\w\",\n  \"b\": [\"p\", \"\", true, 1.5],\n  \"u\": \"é\\u0001\\n\\r\"\n}", MillerValueText.Of(value));
    }
}
