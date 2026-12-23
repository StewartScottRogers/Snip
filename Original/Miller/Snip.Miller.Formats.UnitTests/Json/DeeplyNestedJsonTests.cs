using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// A record nested 100,000 deep, which mlr 6.24.0 reads and writes; a walk of it that calls itself ends the process in
/// a stack overflow, which nothing can catch.
/// </summary>
[TestClass]
public sealed class DeeplyNestedJsonTests
{
    private const int Levels = 100_000;

    [TestMethod]
    public void JsonLines_DeepArrays_AreReadAndWrittenAsTheyWere() => AssertCopied(Nested("[", string.Empty, "]"));

    [TestMethod]
    public void JsonLines_DeepMaps_AreReadAndWrittenAsTheyWere() => AssertCopied(Nested("{\"b\": ", "1", "}"));

    [TestMethod]
    public void ReadRecords_DeepArraysNeverClosed_IsMillersPrematureEnd()
    {
        JsonRecordReader reader = new(new RecordReaderOptions(), new JsonListInput());
        using StringReader input = new("{\"a\": " + Repeat("[", Levels));

        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(input, TextWriter.Null).ToList());

        Assert.AreEqual("mlr: JSON parser: unexpected premature EOF", exception.Message);
    }

    /// <summary>Stacked output grows with the square of the depth, so this goes less deep; the walk is the same at any depth.</summary>
    [TestMethod]
    public void WriteRecord_StackedDeepArrays_IndentsEachLevel()
    {
        const int levels = 3_000;
        MillerValue value = MillerValue.FromArray([]);
        for (int level = 1; level < levels; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        MillerMap record = new();
        record.Put("a", value);
        using StringWriter output = new();

        new DkvpRecordWriter(new RecordWriterOptions()).WriteRecord(record, output);

        string[] lines = output.ToString().Split('\n');
        Assert.AreEqual("a=[", lines[0]);
        Assert.AreEqual(new string(' ', 2 * (levels - 1)) + "[]", lines[levels - 1]);
        Assert.AreEqual("]", lines[(2 * levels) - 2]);
    }

    private static void AssertCopied(string nested)
    {
        string input = "{\"a\": " + nested + "}\n";

        (string records, _) = RoundTrip.Run(new JsonLinesRecordReader(new RecordReaderOptions()), new JsonLinesRecordWriter(quoteAll: false), input);

        Assert.IsTrue(input == records, "The record was not written as it was read.");
    }

    private static string Nested(string opening, string innermost, string closing) => Repeat(opening, Levels) + innermost + Repeat(closing, Levels);

    private static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));
}
