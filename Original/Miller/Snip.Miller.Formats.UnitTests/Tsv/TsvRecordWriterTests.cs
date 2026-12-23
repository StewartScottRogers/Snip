using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Tsv;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --itsv --otsv [flags] cat</c> or <c>mlr --idkvp --otsv [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class TsvRecordWriterTests
{
    private const string Mixed = "a\ta\tb\r\n1\t\tx\\ty\\nz\\r\\\\w\\q\\\n#c\n\n0x1F\t-2.50\tabc\n";

    [TestMethod]
    public void WriteRecord_TsvRoundTrip_WritesAsMillerDoes()
    {
        Assert.AreEqual("a\ta_2\tb\n1\t\tx\\ty\\nz\\r\\\\w\\\\q\\\\\n\t\t\n0x1F\t-2.50\tabc\n", RoundTripTsv(Mixed, headerless: false));
    }

    [TestMethod]
    public void WriteRecord_Headerless_LeavesOutTheHeaderLine()
    {
        Assert.AreEqual("1\t\tx\\ty\\nz\\r\\\\w\\\\q\\\\\n\t\t\n0x1F\t-2.50\tabc\n", RoundTripTsv(Mixed, headerless: true));
    }

    [TestMethod]
    public void WriteRecord_EscapesNamesAndValues()
    {
        MillerMap record = new();
        record.Put("a\tk", MillerValue.FromString("x\ty"));
        record.Put("b", MillerValue.FromString("p\nq"));
        record.Put("c", MillerValue.FromString("r\\s"));
        record.Put("d", MillerValue.FromString("u\rv"));

        Assert.AreEqual("a\\tk\tb\tc\td\nx\\ty\tp\\nq\tr\\\\s\tu\\rv\n", Write([record], new RecordWriterOptions(), headerless: false));
    }

    [TestMethod]
    public void WriteRecord_PrefixOfHeader_FillsWithEmptyValues()
    {
        Assert.AreEqual("a\tb\n1\t2\n3\t\n\t\n", WriteDkvp("a=1,b=2\na=3\n\n"));
    }

    [TestMethod]
    public void WriteRecord_HeaderIsPrefixOfRecord_WritesAllValues()
    {
        Assert.AreEqual("a\n1\n3\t4\n", WriteDkvp("a=1\na=3,b=4\n"));
    }

    [TestMethod]
    public void WriteRecord_EmptyFirstRecord_WritesEmptyHeaderAndLine()
    {
        Assert.AreEqual("\n\n3\t4\n", WriteDkvp("\na=3,b=4\n"));
        Assert.AreEqual("\n3\t4\n", Write(ReadDkvp("\na=3,b=4\n"), new RecordWriterOptions(), headerless: true));
    }

    [TestMethod]
    public void WriteRecord_SchemaChange_FailsAfterEarlierRecords()
    {
        using StringWriter output = new();
        TsvRecordWriter writer = new(new RecordWriterOptions(), headerlessOutput: false);
        List<MillerMap> records = ReadDkvp("a=1,b=2,c=3\na=5,c=6\n");
        writer.WriteRecord(records[0], output);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => writer.WriteRecord(records[1], output));

        Assert.AreEqual("mlr: TSV schema change: first keys \"a\tb\tc\"; current keys \"a\tc\"\nmlr: exiting due to data error", error.Message);
        Assert.AreEqual("a\tb\tc\n1\t2\t3\n", output.ToString());
    }

    [TestMethod]
    public void WriteRecord_SchemaChangeFromJsonLines_EndsWithMillersExitingLine()
    {
        TsvRecordWriter writer = new(new RecordWriterOptions(), headerlessOutput: false);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(
            () => RoundTrip.Run(new JsonLinesRecordReader(new RecordReaderOptions()), writer, "{\"a\":1,\"n\":null}\n{\"b\":2}\n"));

        Assert.AreEqual("mlr: TSV schema change: first keys \"a\tn\"; current keys \"b\"\nmlr: exiting due to data error", error.Message);
    }

    [TestMethod]
    public void WriteRecord_CrLfRecordSeparator_EndsEachLineWithIt()
    {
        Assert.AreEqual("a\tb\r\n1\t2\r\n", Write(ReadDkvp("a=1,b=2\n"), new RecordWriterOptions { FieldSeparator = "\t", RecordSeparator = "\r\n" }, headerless: false));
    }

    [TestMethod]
    public void Constructor_AlteredSeparators_FailsAsMillerDoes()
    {
        Assert.AreEqual("mlr: for TSV, OFS cannot be altered", Assert.ThrowsExactly<MillerFormatException>(() => new TsvRecordWriter(new RecordWriterOptions { FieldSeparator = ";" }, headerlessOutput: false)).Message);
        Assert.AreEqual("mlr: for TSV, ORS must be newline or carriage-return/newline", Assert.ThrowsExactly<MillerFormatException>(() => new TsvRecordWriter(new RecordWriterOptions { RecordSeparator = ";" }, headerlessOutput: false)).Message);
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        TsvRecordWriter writer = new(new RecordWriterOptions(), headerlessOutput: false);

        Assert.ThrowsExactly<ArgumentNullException>(() => new TsvRecordWriter(null!, headerlessOutput: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
    }

    private static string RoundTripTsv(string input, bool headerless)
    {
        TsvRecordReader reader = new(new RecordReaderOptions { Comments = CommentHandling.Skip }, new TsvInputOptions { AllowRaggedInput = true });
        TsvRecordWriter writer = new(new RecordWriterOptions(), headerless);
        return RoundTrip.Run(reader, writer, input).Records;
    }

    private static string WriteDkvp(string input) => Write(ReadDkvp(input), new RecordWriterOptions(), headerless: false);

    private static List<MillerMap> ReadDkvp(string input)
    {
        using StringReader text = new(input);
        return [.. new DkvpRecordReader(new RecordReaderOptions()).ReadRecords(text, TextWriter.Null)];
    }

    private static string Write(IEnumerable<MillerMap> records, RecordWriterOptions options, bool headerless)
    {
        using StringWriter output = new();
        TsvRecordWriter writer = new(options, headerless);
        foreach (MillerMap record in records)
        {
            writer.WriteRecord(record, output);
        }

        writer.EndOfStream(output);
        return output.ToString();
    }

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_WritesJsonWithEscapedLineFeeds() =>
        Assert.AreEqual(
            "a\tm\tr\te\tf\n1\t{\\n  \"p|q\": \"│\",\\n  \"y\": [\\n    1,\\n    {\\n      \"z\": 31\\n    }\\n  ]\\n}\t[1, \"b,c\"]\t{}\t[]\n",
            CollectionFields.Write(new TsvRecordWriter(new RecordWriterOptions(), headerlessOutput: false)));
}
