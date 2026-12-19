using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>Join-field texts, measured with mlr 6.24.0's <c>string(...)</c>, which gives the same <c>String()</c> join groups by.</summary>
[TestClass]
public sealed class JoinValueTextTests
{
    private static MillerMap MapOf(params (string Name, MillerValue Value)[] fields)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in fields)
        {
            map.Put(name, value);
        }

        return map;
    }

    [TestMethod]
    public void Of_Scalar_IsItsOutputText()
    {
        Assert.AreEqual("0x1F", JoinValueText.Of(MillerValue.InferFromText("0x1F")));
        Assert.AreEqual("abc", JoinValueText.Of(MillerValue.FromString("abc")));
        Assert.AreEqual(string.Empty, JoinValueText.Of(MillerValue.Empty));
    }

    /// <summary>Measured: <c>string({"a":1,"b":[1,2]})</c>.</summary>
    [TestMethod]
    public void Of_Map_IsMultiLineJson()
    {
        MillerValue value = MillerValue.FromMap(MapOf(("a", MillerValue.FromInt(1)), ("b", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(2)]))));

        Assert.AreEqual("{\n  \"a\": 1,\n  \"b\": [1, 2]\n}", JoinValueText.Of(value));
    }

    /// <summary>Measured: <c>string([3,{"x":"y"}])</c>.</summary>
    [TestMethod]
    public void Of_ArrayHoldingAMap_IsMultiLineJson()
    {
        MillerValue value = MillerValue.FromArray([MillerValue.FromInt(3), MillerValue.FromMap(MapOf(("x", MillerValue.FromString("y"))))]);

        Assert.AreEqual("[\n  3,\n  {\n    \"x\": \"y\"\n  }\n]", JoinValueText.Of(value));
    }

    /// <summary>Measured: <c>string([[1,2],[3]])</c>, <c>string([])</c> and <c>string({})</c>.</summary>
    [TestMethod]
    public void Of_NestedAndEmptyCollections_AsMlr()
    {
        MillerValue nested = MillerValue.FromArray([MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(2)]), MillerValue.FromArray([MillerValue.FromInt(3)])]);

        Assert.AreEqual("[\n  [1, 2],\n  [3]\n]", JoinValueText.Of(nested));
        Assert.AreEqual("[]", JoinValueText.Of(MillerValue.FromArray([])));
        Assert.AreEqual("{}", JoinValueText.Of(MillerValue.FromMap(new MillerMap())));
    }

    /// <summary>Measured: <c>string({"a":{"b":"c\"d"},"e":[]})</c> and <c>string({"t":true,"f":1.50})</c>.</summary>
    [TestMethod]
    public void Of_NestedMapWithQuotesBooleansAndFloats_AsMlr()
    {
        MillerValue quoted = MillerValue.FromMap(MapOf(("a", MillerValue.FromMap(MapOf(("b", MillerValue.FromString("c\"d"))))), ("e", MillerValue.FromArray([]))));
        MillerValue scalars = MillerValue.FromMap(MapOf(("t", MillerValue.True), ("f", MillerValue.InferFromText("1.50")), ("n", MillerValue.Null)));

        Assert.AreEqual("{\n  \"a\": {\n    \"b\": \"c\\\"d\"\n  },\n  \"e\": []\n}", JoinValueText.Of(quoted));
        Assert.AreEqual("{\n  \"t\": true,\n  \"f\": 1.50,\n  \"n\": null\n}", JoinValueText.Of(scalars));
    }

    [TestMethod]
    public void Of_StringsInCollections_AreJsonEscaped()
    {
        MillerValue value = MillerValue.FromArray([MillerValue.FromString("a\\b\n\t\r\u0001é"), MillerValue.Empty]);

        Assert.AreEqual("[\"a\\\\b\\n\\t\\r\\u0001é\", \"\"]", JoinValueText.Of(value));
    }
}
