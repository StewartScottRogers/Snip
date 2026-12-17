using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ijson --ojson [flags] cat</c> on <see cref="JsonFixture.Input"/>.</summary>
[TestClass]
public sealed class JsonRecordWriterTests
{
    private const string Stacked =
        "{\n  \"a\": 1,\n  \"b\": \"x\",\n  \"c\": \"3\",\n  \"d\": 1.50,\n  \"f\": true,\n  \"g\": null,\n  \"h\": [\n    1,\n    {\n      \"x\": 2\n    },\n    []\n  ],\n  \"i\": {},\n  \"j\": {\n    \"k\": {\n      \"l\": \"m\"\n    }\n  },\n  \"s\": \"q\\\"b\\\\s/\\t\\n\u00e9\\u0001\ud83d\ude00\",\n  \"n\": -0.0e5,\n  \"e\": \"\"\n}";

    private const string StackedSecond = "{\n  \"z\": [1, 2, \"x\", false]\n}";

    private const string SingleLine =
        "{\"a\": 1, \"b\": \"x\", \"c\": \"3\", \"d\": 1.50, \"f\": true, \"g\": null, \"h\": [1, {\"x\": 2}, []], \"i\": {}, \"j\": {\"k\": {\"l\": \"m\"}}, \"s\": \"q\\\"b\\\\s/\\t\\n\u00e9\\u0001\ud83d\ude00\", \"n\": -0.0e5, \"e\": \"\"}";

    private const string SingleLineSecond = "{\"z\": [1, 2, \"x\", false]}";

    [TestMethod]
    public void WriteRecord_Defaults_StacksAndWrapsInAList()
    {
        Assert.AreEqual("[\n" + Stacked + ",\n" + StackedSecond + ",\n{}\n]\n", Write(new JsonWriterOptions()));
    }

    [TestMethod]
    public void WriteRecord_JvStack_StacksEachField()
    {
        Assert.AreEqual("[\n" + Stacked + ",\n" + StackedSecond + ",\n{}\n]\n", Write(new JsonWriterOptions { VerticalStack = true }));
    }

    [TestMethod]
    public void WriteRecord_NoJvStack_WritesEachRecordOnOneLine()
    {
        Assert.AreEqual("[\n" + SingleLine + ",\n" + SingleLineSecond + ",\n{}\n]\n", Write(new JsonWriterOptions { VerticalStack = false }));
    }

    [TestMethod]
    public void WriteRecord_JlistWrap_WrapsInBrackets()
    {
        Assert.AreEqual("[\n" + SingleLine + ",\n" + SingleLineSecond + ",\n{}\n]\n", Write(new JsonWriterOptions { VerticalStack = false, ListWrap = true }));
    }

    [TestMethod]
    public void WriteRecord_NoJlistWrap_WritesRecordsOneAfterAnother()
    {
        Assert.AreEqual(Stacked + "\n" + StackedSecond + "\n{}\n", Write(new JsonWriterOptions { ListWrap = false }));
    }

    [TestMethod]
    public void WriteRecord_NoJvStackNoJlistWrap_WritesOneRecordPerLine()
    {
        Assert.AreEqual(SingleLine + "\n" + SingleLineSecond + "\n{}\n", Write(new JsonWriterOptions { VerticalStack = false, ListWrap = false }));
    }

    [TestMethod]
    public void WriteRecord_JvQuoteAll_QuotesEveryScalar()
    {
        const string expected =
            "[\n{\n  \"a\": \"1\",\n  \"b\": \"x\",\n  \"c\": \"3\",\n  \"d\": \"1.50\",\n  \"f\": \"true\",\n  \"g\": \"null\",\n  \"h\": [\n    \"1\",\n    {\n      \"x\": \"2\"\n    },\n    []\n  ],\n  \"i\": {},\n  \"j\": {\n    \"k\": {\n      \"l\": \"m\"\n    }\n  },\n  \"s\": \"q\\\"b\\\\s/\\t\\n\u00e9\\u0001\ud83d\ude00\",\n  \"n\": \"-0.0e5\",\n  \"e\": \"\"\n},\n{\n  \"z\": [\"1\", \"2\", \"x\", \"false\"]\n},\n{}\n]\n";

        Assert.AreEqual(expected, Write(new JsonWriterOptions { QuoteAll = true }));
    }

    [TestMethod]
    [DataRow(true, "[\n]\n")]
    [DataRow(false, "")]
    public void EndOfStream_NoRecords_WrapsOnlyWhenTheInputHadAList(bool inputHadList, string expected)
    {
        JsonListInput listInput = new();
        JsonRecordReader reader = new(new RecordReaderOptions(), listInput);

        (string records, _) = RoundTrip.Run(reader, new JsonRecordWriter(new JsonWriterOptions(), listInput), inputHadList ? "[]" : " ");

        Assert.AreEqual(expected, records);
    }

    [TestMethod]
    public void EndOfStream_NoRecordsWithoutListWrap_WritesNothing()
    {
        JsonListInput listInput = new();
        JsonRecordReader reader = new(new RecordReaderOptions(), listInput);

        (string records, _) = RoundTrip.Run(reader, new JsonRecordWriter(new JsonWriterOptions { ListWrap = false }, listInput), "[]");

        Assert.AreEqual(string.Empty, records);
    }

    /// <summary>Measured: <c>mlr --json cat</c> on <c>{"a":[{}],"b":[[]]}</c> stacks an array that holds a map or an array, even an empty one.</summary>
    [TestMethod]
    public void WriteRecord_ArrayOfEmptyCollections_StacksIt()
    {
        (string records, _) = RoundTrip.Run(new JsonRecordReader(new RecordReaderOptions(), new JsonListInput()), new JsonRecordWriter(new JsonWriterOptions(), new JsonListInput()), "{\"a\":[{}],\"b\":[[]]}");

        Assert.AreEqual("[\n{\n  \"a\": [\n    {}\n  ],\n  \"b\": [\n    []\n  ]\n}\n]\n", records);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JsonRecordWriter(null!, new JsonListInput()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new JsonRecordWriter(new JsonWriterOptions(), null!));
    }

    [TestMethod]
    public void WriteRecordAndEndOfStream_NullArguments_Throw()
    {
        JsonRecordWriter writer = new(new JsonWriterOptions(), new JsonListInput());
        JsonLinesRecordWriter lines = new(quoteAll: false);
        using StringWriter output = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, output));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.EndOfStream(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => lines.WriteRecord(null!, output));
        Assert.ThrowsExactly<ArgumentNullException>(() => lines.WriteRecord(new MillerMap(), null!));
    }

    private static string Write(JsonWriterOptions options)
    {
        JsonListInput listInput = new();
        (string records, _) = RoundTrip.Run(new JsonRecordReader(new RecordReaderOptions(), listInput), new JsonRecordWriter(options, listInput), JsonFixture.Input);
        return records;
    }
}
