using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class MillerJsonTextTests
{
    [TestMethod]
    public void Encode_NestedMap_GivesMillersMultiLineJson()
    {
        MillerMap inner = new();
        inner.Put("h", MillerValue.FromArray([]));
        MillerMap pair = new();
        pair.Put("a", MillerValue.FromString("b"));
        MillerMap holder = new();
        holder.Put("k", MillerValue.FromArray([MillerValue.InferFromText("1"), MillerValue.FromMap(pair)]));
        MillerMap map = new();
        map.Put("q", MillerValue.FromString("a\"b\\c\td\u00e9\u0001/<>&\b\f\n\r"));
        map.Put("e", MillerValue.FromMap(new MillerMap()));
        map.Put("f", MillerValue.FromArray([]));
        map.Put("g", MillerValue.FromArray([MillerValue.FromArray([MillerValue.InferFromText("1"), MillerValue.InferFromText("2")]), MillerValue.FromMap(inner)]));
        map.Put("n", MillerValue.Null);
        map.Put("b", MillerValue.True);
        map.Put("y", MillerValue.Empty);
        map.Put("w", MillerValue.InferFromText("1.500"));
        map.Put("m", MillerValue.FromMap(holder));

        string text = MillerJsonText.Encode(MillerValue.FromMap(map));

        // Measured: mlr --ijson --onidx nest --explode --values --across-fields --nested-fs '~' -f x
        Assert.AreEqual(
            "{\n  \"q\": \"a\\\"b\\\\c\\tdé\\u0001/<>&\\b\\f\\n\\r\",\n  \"e\": {},\n  \"f\": [],\n  \"g\": [\n    [1, 2],\n    {\n      \"h\": []\n    }\n  ],\n" +
            "  \"n\": null,\n  \"b\": true,\n  \"y\": \"\",\n  \"w\": 1.500,\n  \"m\": {\n    \"k\": [\n      1,\n      {\n        \"a\": \"b\"\n      }\n    ]\n  }\n}",
            text);
    }

    [TestMethod]
    public void Encode_ArrayOfScalars_GivesOneLine()
    {
        MillerValue array = MillerValue.FromArray([MillerValue.InferFromText("1"), MillerValue.FromString("s;t")]);

        string text = MillerJsonText.Encode(array);

        Assert.AreEqual("[1, \"s;t\"]", text);
    }
}
