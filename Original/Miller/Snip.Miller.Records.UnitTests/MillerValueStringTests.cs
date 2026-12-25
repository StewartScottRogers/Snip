using System.Text;

namespace Snip.Miller.Records;

/// <summary>
/// The text of a value as mlr 6.24.0 gives it, measured as <c>stats1 -a mode</c> and <c>nest --explode --values</c> of a
/// field set by <c>put</c>. The deep values are what a walk that calls itself ends the process on.
/// </summary>
[TestClass]
public sealed class MillerValueStringTests
{
    private const int Levels = 100_000;

    [TestMethod]
    [DataRow("0x1F")]
    [DataRow("2.50")]
    [DataRow("abc")]
    [DataRow("")]
    public void Of_Scalar_IsItsOutputText(string text)
    {
        MillerValue value = MillerValue.InferFromText(text);

        Assert.AreEqual(text, MillerValueString.Of(value));
        Assert.AreEqual(text, MillerValueString.KeyOf(value));
    }

    [TestMethod]
    public void Of_NestedMap_IsMultiLineWithScalarArraysOnOneLine()
    {
        MillerMap inner = new();
        inner.Put("h", MillerValue.FromArray([]));
        MillerMap map = new();
        map.Put("e", MillerValue.FromMap(new MillerMap()));
        map.Put("g", MillerValue.FromArray([MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(2)]), MillerValue.FromMap(inner)]));
        map.Put("n", MillerValue.Null);
        map.Put("b", MillerValue.True);
        map.Put("y", MillerValue.Empty);
        map.Put("r", MillerValue.Error);
        MillerValue value = MillerValue.FromMap(map);

        string text = MillerValueString.Of(value);

        Assert.AreEqual(
            "{\n  \"e\": {},\n  \"g\": [\n    [1, 2],\n    {\n      \"h\": []\n    }\n  ],\n  \"n\": null,\n  \"b\": true,\n  \"y\": \"\",\n  \"r\": (error)\n}",
            text);
        Assert.AreEqual(text, MillerValueString.KeyOf(value));
    }

    [TestMethod]
    public void Of_StringsAndNames_AreEscapedAsMillerDoes()
    {
        MillerMap map = new();
        map.Put("k\"", MillerValue.FromString("a\"b\\c\tdé\u0001/<>&\b\f\n\r"));

        string text = MillerValueString.Of(MillerValue.FromMap(map));

        Assert.AreEqual("{\n  \"k\\\"\": \"a\\\"b\\\\c\\tdé\\u0001/<>&\\b\\f\\n\\r\"\n}", text);
    }

    [TestMethod]
    public void Of_BytesInACollection_AreAQuotedString() =>
        Assert.AreEqual("[\"7879\"]", MillerValueString.Of(MillerValue.FromArray([MillerValue.FromBytes([0x78, 0x79])])));

    /// <summary>Measured: numbers JSON cannot write as they were read are written as their value.</summary>
    [TestMethod]
    [DataRow("0x1F", "31")]
    [DataRow("+31", "31")]
    [DataRow("-0", "0")]
    [DataRow("1.", "1")]
    [DataRow(".5", "0.5")]
    [DataRow("1e5", "1e5")]
    [DataRow("1.50", "1.50")]
    [DataRow("-7", "-7")]
    public void Of_NumberInACollection_IsAJsonNumber(string read, string expected) =>
        Assert.AreEqual("[" + expected + "]", MillerValueString.Of(MillerValue.FromArray([MillerValue.InferFromText(read)])));

    [TestMethod]
    public void Of_ComputedFloatInACollection_IsWrittenWithoutExponent() =>
        Assert.AreEqual("[0.0000001, +Inf]", MillerValueString.Of(MillerValue.FromArray([MillerValue.FromFloat(1e-7), MillerValue.FromFloat(double.PositiveInfinity)])));

    [TestMethod]
    public void Of_ArraysNested3000Deep_IndentsEachLevel()
    {
        string text = MillerValueString.Of(NestedArrays(3_000));

        Assert.IsTrue(FullText(3_000) == text, "The text is not the arrays, each level indented two more spaces.");
    }

    [TestMethod]
    public void Of_TextLongerThanAString_ThrowsWithoutMakingIt()
    {
        MillerTextTooLongException exception = Assert.ThrowsExactly<MillerTextTooLongException>(() => MillerValueString.Of(NestedArrays(Levels)));

        Assert.AreEqual("mlr: a deeply nested value's JSON text would be 20000000000 characters, which is too long.", exception.Message);
    }

    [TestMethod]
    public void KeyOf_DeepArrays_IsInLineWithTheirSize()
    {
        string key = MillerValueString.KeyOf(NestedArrays(Levels));

        Assert.IsLessThan(300L * Levels, key.Length);
    }

    [TestMethod]
    public void KeyOf_DeepMaps_TellsThemApart()
    {
        string first = MillerValueString.KeyOf(NestedMaps(MillerValue.FromInt(1)));
        string same = MillerValueString.KeyOf(NestedMaps(MillerValue.FromInt(1)));
        string other = MillerValueString.KeyOf(NestedMaps(MillerValue.FromInt(2)));

        Assert.IsTrue(first == same, "Equal maps have different keys.");
        Assert.IsFalse(first == other, "Different maps have the same key.");
    }

    /// <summary>Past the widest indentation a map still sorts against an array, and a longer array against a shorter one, as the full texts do.</summary>
    [TestMethod]
    public void KeyOf_DeepValues_OrderAsTheirFullTexts()
    {
        MillerValue one = MillerValue.FromInt(1);
        MillerValue[] innermost =
        [
            one, MillerValue.FromArray([]), MillerValue.FromArray([one]), MillerValue.FromArray([one, one]), MillerValue.FromArray([one, MillerValue.FromArray([])]),
            MillerValue.FromMap(new MillerMap()), NestedMaps(one, 1), MillerValue.FromString("x"),
        ];
        MillerValue[] deep = [.. innermost.Select(value => NestedArrays(100, value))];

        foreach (MillerValue left in deep)
        {
            foreach (MillerValue right in deep)
            {
                int full = Math.Sign(string.CompareOrdinal(MillerValueString.Of(left), MillerValueString.Of(right)));
                Assert.AreEqual(full, Math.Sign(string.CompareOrdinal(MillerValueString.KeyOf(left), MillerValueString.KeyOf(right))));
            }
        }
    }

    [TestMethod]
    public void CodePointLengthOf_Scalar_CountsCodePoints() =>
        Assert.AreEqual(3L, MillerValueString.CodePointLengthOf(MillerValue.FromString("a\U0001F600é")));

    [TestMethod]
    public void CodePointLengthOf_DeepArrays_IsTheFullTextsLength()
    {
        Assert.AreEqual(FullText(200).Length, MillerValueString.CodePointLengthOf(NestedArrays(200)));
        Assert.AreEqual(20_000_000_000L, MillerValueString.CodePointLengthOf(NestedArrays(Levels)));
    }

    [TestMethod]
    public void EveryText_Absent_IsMillersNameForIt()
    {
        Assert.AreEqual("(absent)", MillerValueString.Of(MillerValue.Absent));
        Assert.AreEqual("(absent)", MillerValueString.KeyOf(MillerValue.Absent));
        Assert.AreEqual("(absent)", MillerValueString.OriginalKeyOf(MillerValue.Absent));
        Assert.AreEqual(8L, MillerValueString.CodePointLengthOf(MillerValue.Absent));
    }

    /// <summary>mlr ends its program where it needs such a text.</summary>
    [TestMethod]
    public void EveryText_AbsentInArray_Throws()
    {
        MillerValue array = MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.Absent]);

        MillerAbsentTextException exception = Assert.ThrowsExactly<MillerAbsentTextException>(() => MillerValueString.Of(array));
        Assert.AreEqual("mlr: internal coding error: absent-values should not have been assigned", exception.Message);
        Assert.ThrowsExactly<MillerAbsentTextException>(() => MillerValueString.KeyOf(array));
        Assert.ThrowsExactly<MillerAbsentTextException>(() => MillerValueString.OriginalKeyOf(array));
        Assert.ThrowsExactly<MillerAbsentTextException>(() => MillerValueString.CodePointLengthOf(array));
    }

    private static MillerValue NestedArrays(int levels) => NestedArrays(levels - 1, MillerValue.FromArray([]));

    private static MillerValue NestedArrays(int levels, MillerValue innermost)
    {
        MillerValue value = innermost;
        for (int level = 0; level < levels; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        return value;
    }

    private static MillerValue NestedMaps(MillerValue innermost, int levels = Levels)
    {
        MillerValue value = innermost;
        for (int level = 0; level < levels; level++)
        {
            MillerMap map = new();
            map.Put("b", value);
            value = MillerValue.FromMap(map);
        }

        return value;
    }

    private static string FullText(int levels)
    {
        StringBuilder text = new();
        for (int level = 0; level < levels - 1; level++)
        {
            text.Append(' ', 2 * level).Append("[\n");
        }

        text.Append(' ', 2 * (levels - 1)).Append("[]");
        for (int level = levels - 2; level >= 0; level--)
        {
            text.Append('\n').Append(' ', 2 * level).Append(']');
        }

        return text.ToString();
    }
}
