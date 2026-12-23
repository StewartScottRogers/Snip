using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Json;

/// <summary><c>json.dump</c> and <c>json.dumps</c>, pinned from CPython 3.14's <c>Lib/json/encoder.py</c>.</summary>
[TestClass]
public sealed class PythonJsonEncoderTests
{
    [TestMethod]
    public void Dump_StringWithEscapes_EscapesOnlyQuotesBackslashesAndControls()
    {
        string text = Dump("q\"b\\s/\b\f\n\r\t\u0001\u001f\u007f\u00e9", null);

        Assert.AreEqual("\"q\\\"b\\\\s/\\b\\f\\n\\r\\t\\u0001\\u001f\u007f\u00e9\"", text);
    }

    [TestMethod]
    public void Dump_KeysOfEachKind_WritesThemAsStrings()
    {
        PythonDict dict = new();
        dict.Set("s", 1.0);
        dict.Set(2.5, double.PositiveInfinity);
        dict.Set(double.NaN, double.NegativeInfinity);
        dict.Set(null, double.NaN);

        Assert.AreEqual("{\"s\": 1.0, \"2.5\": Infinity, \"NaN\": -Infinity, \"null\": NaN}", Dump(dict, null));
    }

    [TestMethod]
    public void Dump_NestedWithIndent_IndentsEachLevelAndKeepsEmptyContainersShort()
    {
        PythonDict inner = new();
        inner.Set("x", new List<object?> { BigInteger.One, new List<object?>() });
        PythonDict dict = new();
        dict.Set("a", inner);
        dict.Set("b", new PythonDict());

        Assert.AreEqual("{\n  \"a\": {\n    \"x\": [\n      1,\n      []\n    ]\n  },\n  \"b\": {}\n}", Dump(dict, 2));
    }

    [TestMethod]
    public void Dump_IndentTooLargeForAnIndex_RaisesOverflowError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Dump(null, BigInteger.Pow(2, 63)));

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual("cannot fit 'int' into an index-sized integer", error.Message);
    }

    [TestMethod]
    public void Dump_IndentTooLargeForAString_RaisesMemoryError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Dump(null, long.MaxValue));

        Assert.AreEqual("MemoryError", error.TypeName);
    }

    [TestMethod]
    public void Dump_ValueJsonCannotWrite_WritesWhatTheDefaultReturns()
    {
        using StringWriter output = new();
        PythonJsonEncoder encoder = new(output, indent: null, ensureAscii: false, value => new List<object?> { value.ToString() });

        encoder.Dump(new List<object?> { PythonDecimal.Parse("1.50"), false });

        Assert.AreEqual("[[\"1.50\"], false]", output.ToString());
    }

    [TestMethod]
    public void Dump_ValueJsonCannotWriteWithoutADefault_WritesWhatCameBeforeThenRaisesTypeError()
    {
        using StringWriter output = new();
        PythonJsonEncoder encoder = new(output, BigInteger.One, ensureAscii: false, defaultValue: null);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => encoder.Dump(new List<object?> { "a", PythonDecimal.Parse("1") }));

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual("Object of type Decimal is not JSON serializable", error.Message);
        Assert.AreEqual("[\n \"a\",\n ", output.ToString());
    }

    [TestMethod]
    public void Dumps_EveryValue_WritesPythonsDefaults()
    {
        PythonDict value = new();
        value.Set("n", null);
        value.Set("t", true);
        value.Set("f", false);
        value.Set("i", new BigInteger(-3));
        value.Set("x", 1e16);
        value.Set("nan", double.NaN);
        value.Set("inf", double.PositiveInfinity);
        value.Set("ninf", double.NegativeInfinity);
        value.Set("s", "q\"\\\n\r\t\b\f\u0001\u007F\u00E9\U0001F600~");
        value.Set("l", new List<object?> { new BigInteger(1), new List<object?>(), new PythonDict() });

        Assert.AreEqual(
            "{\"n\": null, \"t\": true, \"f\": false, \"i\": -3, \"x\": 1e+16, \"nan\": NaN, \"inf\": Infinity, \"ninf\": -Infinity, "
            + "\"s\": \"q\\\"\\\\\\n\\r\\t\\b\\f\\u0001\\u007f\\u00e9\\ud83d\\ude00~\", \"l\": [1, [], {}]}",
            PythonJsonEncoder.Dumps(value));
    }

    private static string Dump(object? value, BigInteger? indent)
    {
        using StringWriter output = new();
        new PythonJsonEncoder(output, indent, ensureAscii: false, defaultValue: null).Dump(value);
        return output.ToString();
    }
}
