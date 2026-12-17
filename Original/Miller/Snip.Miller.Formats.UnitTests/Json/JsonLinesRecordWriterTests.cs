using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Json;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ijson --ojsonl [flags] cat</c> on <see cref="JsonFixture.Input"/>; <c>--jvstack</c> and <c>--jlistwrap</c> change nothing.</summary>
[TestClass]
public sealed class JsonLinesRecordWriterTests
{
    [TestMethod]
    public void WriteRecord_Records_WritesEachOnOneLine()
    {
        const string expected =
            "{\"a\": 1, \"b\": \"x\", \"c\": \"3\", \"d\": 1.50, \"f\": true, \"g\": null, \"h\": [1, {\"x\": 2}, []], \"i\": {}, \"j\": {\"k\": {\"l\": \"m\"}}, \"s\": \"q\\\"b\\\\s/\\t\\n\u00e9\\u0001\ud83d\ude00\", \"n\": -0.0e5, \"e\": \"\"}\n{\"z\": [1, 2, \"x\", false]}\n{}\n";

        (string records, _) = RoundTrip.Run(new JsonLinesRecordReader(new RecordReaderOptions()), new JsonLinesRecordWriter(quoteAll: false), JsonFixture.Input);

        Assert.AreEqual(expected, records);
    }

    [TestMethod]
    public void WriteRecord_QuoteAll_QuotesEveryScalar()
    {
        const string expected =
            "{\"a\": \"1\", \"b\": \"x\", \"c\": \"3\", \"d\": \"1.50\", \"f\": \"true\", \"g\": \"null\", \"h\": [\"1\", {\"x\": \"2\"}, []], \"i\": {}, \"j\": {\"k\": {\"l\": \"m\"}}, \"s\": \"q\\\"b\\\\s/\\t\\n\u00e9\\u0001\ud83d\ude00\", \"n\": \"-0.0e5\", \"e\": \"\"}\n{\"z\": [\"1\", \"2\", \"x\", \"false\"]}\n{}\n";

        (string records, _) = RoundTrip.Run(new JsonLinesRecordReader(new RecordReaderOptions()), new JsonLinesRecordWriter(quoteAll: true), JsonFixture.Input);

        Assert.AreEqual(expected, records);
    }
}
