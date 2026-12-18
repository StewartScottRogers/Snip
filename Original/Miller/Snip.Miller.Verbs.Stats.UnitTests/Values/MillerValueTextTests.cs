using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// The expected texts were measured from mlr 6.24.0 as stats1's <c>mode</c> of a field set by
/// <c>put</c>, e.g. <c>mlr -n put 'end{...}' then stats1 -a mode -f x</c>.
/// </summary>
[TestClass]
public sealed class MillerValueTextTests
{
    [TestMethod]
    public void Of_Scalar_IsItsOutputText()
    {
        MillerValue value = MillerValue.InferFromText("2.50");

        string text = MillerValueText.Of(value);

        Assert.AreEqual("2.50", text);
    }

    [TestMethod]
    public void Of_NestedMap_IsMultiLineJsonWithScalarArraysOnOneLine()
    {
        MillerMap inner = new();
        inner.Put("f", MillerValue.FromArray([]));
        MillerMap map = new();
        map.Put("d", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.InferFromText("2.50"), MillerValue.True]));
        map.Put("e", MillerValue.FromMap(inner));
        map.Put("g", MillerValue.FromString("q\"\\é\t"));

        string text = MillerValueText.Of(MillerValue.FromMap(map));

        Assert.AreEqual("{\n  \"d\": [1, 2.50, true],\n  \"e\": {\n    \"f\": []\n  },\n  \"g\": \"q\\\"\\\\é\\t\"\n}", text);
    }

    [TestMethod]
    public void Of_ArrayHoldingCollections_IsMultiLine()
    {
        MillerValue value = MillerValue.FromArray(
        [
            MillerValue.FromArray([MillerValue.FromInt(1)]),
            MillerValue.FromArray([MillerValue.FromInt(2), MillerValue.FromMap(new MillerMap())]),
        ]);

        string text = MillerValueText.Of(value);

        Assert.AreEqual("[\n  [1],\n  [\n    2,\n    {}\n  ]\n]", text);
    }

    [TestMethod]
    public void Of_MapWithEmptyAndControlCharacters_EscapesAsGo()
    {
        MillerMap map = new();
        map.Put("k", MillerValue.FromString("a\u0001b\r\n\b\f"));
        map.Put("v", MillerValue.Empty);

        string text = MillerValueText.Of(MillerValue.FromMap(map));

        Assert.AreEqual("{\n  \"k\": \"a\\u0001b\\r\\n\\b\\f\",\n  \"v\": \"\"\n}", text);
    }

    [TestMethod]
    public void Of_EmptyMap_IsBraces()
    {
        MillerValue value = MillerValue.FromMap(new MillerMap());

        string text = MillerValueText.Of(value);

        Assert.AreEqual("{}", text);
    }

    [TestMethod]
    public void CodePointLength_TextOutsideTheBasicPlane_CountsCodePoints()
    {
        string text = "a\U0001F600é";

        long length = MillerValueText.CodePointLength(text);

        Assert.AreEqual(3L, length);
    }
}
