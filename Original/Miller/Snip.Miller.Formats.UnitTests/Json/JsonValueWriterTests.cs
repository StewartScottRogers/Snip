using System.Text.Json;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>Each expected output was measured with mlr 6.24.0, written here through the JSON Lines writer so each value sits on one line.</summary>
[TestClass]
public sealed class JsonValueWriterTests
{
    /// <summary>Measured: <c>mlr --idkvp --ojsonl cat</c>; a number whose text is not JSON is written as Miller formats its value, and one Miller reads as a string is quoted.</summary>
    [TestMethod]
    public void WriteRecord_NumbersFromTextThatIsNotJson_WritesTheirValue()
    {
        const string input = "a=0b101,b=0o17,c=1_000,d=-0x1F,e=0xFFFFFFFFFFFFFFFF,f=.5,g=5.,h=+3,i=1E5,j=Inf,k=NaN,l=-.5,m=0x1.8p1,n=1e,o=017\n";

        (string records, _) = RoundTrip.Run(new DkvpRecordReader(new RecordReaderOptions()), new JsonLinesRecordWriter(quoteAll: false), input);

        Assert.AreEqual("{\"a\": 5, \"b\": 15, \"c\": \"1_000\", \"d\": -31, \"e\": -1, \"f\": 0.5, \"g\": 5, \"h\": 3, \"i\": 1E5, \"j\": \"Inf\", \"k\": \"NaN\", \"l\": -0.5, \"m\": \"0x1.8p1\", \"n\": \"1e\", \"o\": \"017\"}\n", records);
    }

    /// <summary>Measured: <c>mlr --icsv --ojsonl cat</c> on each text as a CSV field.</summary>
    [TestMethod]
    [DataRow("-0", "0")]
    [DataRow("+0", "0")]
    [DataRow("-0x0", "0")]
    [DataRow("-0b0", "0")]
    [DataRow("-0.0", "-0.0")]
    [DataRow("+5", "5")]
    [DataRow("-5", "-5")]
    public void WriteRecord_SignedNumber_WritesMillersText(string field, string expected)
    {
        MillerMap record = new();
        record.Put("k", MillerValue.InferFromText(field));
        using StringWriter output = new();

        new JsonLinesRecordWriter(quoteAll: false).WriteRecord(record, output);

        Assert.AreEqual($"{{\"k\": {expected}}}\n", output.ToString());
    }

    /// <summary>Measured: <c>mlr -n put 'end{dump {"b": -0.0}}'</c> writes a float zero with its sign.</summary>
    [TestMethod]
    public void WriteRecord_FloatMinusZero_KeepsItsSign()
    {
        MillerMap record = new();
        record.Put("k", MillerValue.FromFloat(-0.0));
        using StringWriter output = new();

        new JsonLinesRecordWriter(quoteAll: false).WriteRecord(record, output);

        Assert.AreEqual("{\"k\": -0}\n", output.ToString());
    }

    /// <summary>Measured: <c>mlr --ojson put '$c = 1/0; $d = -1/0; $f = 3.0 * 1; $h = 0/0; $x = asserting_error(...)'</c> writes computed values unquoted.</summary>
    [TestMethod]
    public void WriteRecord_ComputedValues_WritesThemUnquoted()
    {
        MillerMap record = new();
        record.Put("c", MillerValue.FromFloat(double.PositiveInfinity));
        record.Put("d", MillerValue.FromFloat(double.NegativeInfinity));
        record.Put("f", MillerValue.FromFloat(3.0));
        record.Put("h", MillerValue.FromFloat(double.NaN));
        record.Put("e", MillerValue.FromInt(16));
        record.Put("x", MillerValue.Error);
        using StringWriter output = new();

        new JsonLinesRecordWriter(quoteAll: false).WriteRecord(record, output);

        Assert.AreEqual("{\"c\": +Inf, \"d\": -Inf, \"f\": 3, \"h\": NaN, \"e\": 16, \"x\": (error)}\n", output.ToString());
    }

    /// <summary>Measured: a key is escaped as a string value is, and every control character without a short escape is <c>\u00XX</c>.</summary>
    [TestMethod]
    public void WriteRecord_ControlCharactersAndQuotes_EscapesThem()
    {
        MillerMap record = new();
        record.Put("a\"b\u0001", MillerValue.FromString("\b\f\r\u001f\u007f\u2028x"));
        using StringWriter output = new();

        new JsonLinesRecordWriter(quoteAll: false).WriteRecord(record, output);
        new JsonLinesRecordWriter(quoteAll: false).EndOfStream(output);

        Assert.AreEqual("{\"a\\\"b\\u0001\": \"\\b\\f\\r\\u001f\u007f\u2028x\"}\n", output.ToString());
    }

    /// <summary>Measured: <c>mlr --ijson --ojsonl cat</c>, with and without <c>--jvquoteall</c>; the null is bare and the string <c>null</c> is quoted.</summary>
    [TestMethod]
    [DataRow(false, "{\"g\": null, \"s\": \"null\", \"a\": [null, 1]}\n")]
    [DataRow(true, "{\"g\": \"null\", \"s\": \"null\", \"a\": [\"null\", \"1\"]}\n")]
    public void WriteRecord_NullAndTheStringNull_QuotesOnlyTheStringUnlessQuotingAll(bool quoteAll, string expected)
    {
        MillerMap record = new();
        record.Put("g", MillerValue.Null);
        record.Put("s", MillerValue.FromString("null"));
        record.Put("a", MillerValue.FromArray([MillerValue.Null, MillerValue.FromInt(1)]));
        using StringWriter output = new();

        new JsonLinesRecordWriter(quoteAll).WriteRecord(record, output);

        Assert.AreEqual(expected, output.ToString());
    }

    /// <summary>
    /// Measured: <c>mlr -n --ojsonl put 'end{emit1 {"f": bytes("xy"), ...}}'</c>, with and without <c>--jvquoteall</c>. Hex
    /// reads as a number or as no JSON at all, so mlr quotes it wherever it stands.
    /// </summary>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void WriteRecord_Bytes_QuotesTheirHexAtEveryDepth(bool quoteAll)
    {
        using StringWriter output = new();

        new JsonLinesRecordWriter(quoteAll).WriteRecord(RecordOfBytes(), output);

        Assert.AreEqual(
            "{\"f\": \"7879\", \"g\": \"6a6b\", \"e\": \"\", \"m\": {\"x\": \"7879\", \"y\": {\"z\": \"6a6b\"}}, \"a\": [\"7879\", \"\", [\"6a6b\"], {\"q\": \"7879\"}]}\n",
            output.ToString());
        using JsonDocument read = JsonDocument.Parse(output.ToString());
        Assert.AreEqual("6a6b", read.RootElement.GetProperty("a")[2][0].GetString());
    }

    /// <summary>Measured: <c>mlr -n --ojson put 'end{emit1 {"f": bytes("xy"), ...}}'</c>.</summary>
    [TestMethod]
    public void WriteRecord_BytesStacked_QuotesTheirHexAtEveryDepth()
    {
        const string expected = """
            [
            {
              "f": "7879",
              "g": "6a6b",
              "e": "",
              "m": {
                "x": "7879",
                "y": {
                  "z": "6a6b"
                }
              },
              "a": [
                "7879",
                "",
                ["6a6b"],
                {
                  "q": "7879"
                }
              ]
            }
            ]

            """;

        using StringWriter output = new();
        JsonRecordWriter writer = new(new JsonWriterOptions(), new JsonListInput());

        writer.WriteRecord(RecordOfBytes(), output);
        writer.EndOfStream(output);
        string written = output.ToString();

        Assert.AreEqual(expected.ReplaceLineEndings("\n"), written);
        using JsonDocument read = JsonDocument.Parse(written);
        Assert.AreEqual("7879", read.RootElement[0].GetProperty("m").GetProperty("x").GetString());
    }

    /// <summary>Measured: <c>mlr -n --ojsonl --jvquoteall put 'end{emit1 {"a": [@n, 1]}}'</c> names the absent.</summary>
    [TestMethod]
    public void WriteRecord_AbsentQuotingAll_WritesItsName()
    {
        MillerMap record = new();
        record.Put("a", MillerValue.FromArray([MillerValue.Absent, MillerValue.FromInt(1)]));
        using StringWriter output = new();

        new JsonLinesRecordWriter(quoteAll: true).WriteRecord(record, output);

        Assert.AreEqual("{\"a\": [\"(absent)\", \"1\"]}\n", output.ToString());
    }

    /// <summary>Measured: the record is not begun, not even with the comma before it, and the list is not ended.</summary>
    [TestMethod]
    [DataRow(true, 0, "[\n")]
    [DataRow(true, 1, "[\n{\n  \"a\": 1\n}")]
    [DataRow(false, 0, "")]
    [DataRow(false, 1, "{\n  \"a\": 1\n}\n")]
    public void WriteRecord_AbsentDeepInside_StopsBeforeTheRecord(bool listWrap, int goodRecords, string expected)
    {
        using StringWriter output = new();
        JsonRecordWriter writer = new(new JsonWriterOptions { ListWrap = listWrap }, new JsonListInput());
        for (int number = 0; number < goodRecords; number++)
        {
            writer.WriteRecord(MapOf("a", MillerValue.FromInt(1)), output);
        }

        AssertStops(() => writer.WriteRecord(MapOf("a", NestedArrays(100_000, MillerValue.Absent)), output));

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    public void WriteRecord_AbsentInJsonLines_StopsBeforeTheRecord()
    {
        using StringWriter output = new();

        AssertStops(() => new JsonLinesRecordWriter(quoteAll: false).WriteRecord(MapOf("a", MillerValue.Absent), output));

        Assert.AreEqual(string.Empty, output.ToString());
    }

    private static void AssertStops(Action write)
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(write);
        Assert.AreEqual("mlr: internal coding error: absent-values should not have been assigned\nmlr: exiting due to data error", exception.Message);
        Assert.IsFalse(exception.StopsTheRunAtOnce);
    }

    private static MillerValue NestedArrays(int levels, MillerValue innermost)
    {
        MillerValue value = innermost;
        for (int level = 0; level < levels; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        return value;
    }

    private static MillerMap RecordOfBytes()
    {
        MillerValue digits = MillerValue.FromBytes("xy"u8.ToArray());
        MillerValue letters = MillerValue.FromBytes("jk"u8.ToArray());
        MillerValue none = MillerValue.FromBytes([]);
        MillerMap nested = MapOf("x", digits);
        nested.Put("y", MillerValue.FromMap(MapOf("z", letters)));
        MillerMap record = MapOf("f", digits);
        record.Put("g", letters);
        record.Put("e", none);
        record.Put("m", MillerValue.FromMap(nested));
        record.Put("a", MillerValue.FromArray([digits, none, MillerValue.FromArray([letters]), MillerValue.FromMap(MapOf("q", digits))]));
        return record;
    }

    private static MillerMap MapOf(string key, MillerValue value)
    {
        MillerMap map = new();
        map.Put(key, value);
        return map;
    }
}
