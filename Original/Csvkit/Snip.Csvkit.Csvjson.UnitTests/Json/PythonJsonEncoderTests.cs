using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvjson.Json;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.UnitTests.Json;

/// <summary><c>json.dump(..., ensure_ascii=False, default=default_str_decimal)</c>, pinned from CPython 3.14's <c>Lib/json/encoder.py</c> and csvkit's cli.py.</summary>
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
    public void Dump_AgateValues_WritesThemThroughDefaultStrDecimal()
    {
        List<object?> values =
        [
            PythonDecimal.Parse("1.50"),
            new PythonDate(new DateOnly(2026, 1, 2)),
            new PythonDateTime(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified), null),
            false,
        ];

        Assert.AreEqual("[\"1.50\", \"2026-01-02\", \"2026-01-02T03:04:05\", false]", Dump(values, null));
    }

    [TestMethod]
    public void Dump_TimeDeltaInAList_WritesWhatCameBeforeThenRaisesTypeError()
    {
        using StringWriter output = new();
        PythonJsonEncoder encoder = new(output, BigInteger.One);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => encoder.Dump(new List<object?> { "a", new PythonTimeDelta(0, 0, 0) }));

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual("datetime.timedelta(0) is not JSON serializable", error.Message);
        Assert.AreEqual("[\n \"a\",\n ", output.ToString());
    }

    private static string Dump(object? value, int? indent)
    {
        using StringWriter output = new();
        new PythonJsonEncoder(output, indent).Dump(value);
        return output.ToString();
    }
}
