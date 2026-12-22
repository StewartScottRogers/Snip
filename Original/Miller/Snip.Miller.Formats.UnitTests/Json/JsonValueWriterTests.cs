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
}
