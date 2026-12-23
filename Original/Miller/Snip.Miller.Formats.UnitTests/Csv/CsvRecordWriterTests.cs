using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ijsonl --ocsv [flags] cat</c>.</summary>
[TestClass]
public sealed class CsvRecordWriterTests
{
    [TestMethod]
    public void WriteRecord_ValuesNeedingQuotes_QuotesOnlySeparatorQuoteAndLineBreaks()
    {
        string written = CsvWriterFixture.Write(new CsvRecordWriter(new RecordWriterOptions(), new CsvWriterOptions()), CsvWriterFixture.Quoting);

        Assert.AreEqual("s,t,u,v,w,k y,n\n lead,\"q\"\"x\",\"l\nf\",\"c\rr\",,tab\tx,1\n", written);
    }

    [TestMethod]
    public void WriteRecord_QuoteAll_QuotesEveryField()
    {
        string written = CsvWriterFixture.Write(new CsvRecordWriter(new RecordWriterOptions(), new CsvWriterOptions { QuoteAll = true }), CsvWriterFixture.Quoting);

        Assert.AreEqual("\"s\",\"t\",\"u\",\"v\",\"w\",\"k y\",\"n\"\n\" lead\",\"q\"\"x\",\"l\nf\",\"c\rr\",\"\",\"tab\tx\",\"1\"\n", written);
    }

    [TestMethod]
    public void WriteRecord_FieldSeparator_QuotesFieldsHoldingIt()
    {
        string written = CsvWriterFixture.Write(new CsvRecordWriter(new RecordWriterOptions { FieldSeparator = ";" }, new CsvWriterOptions()), CsvWriterFixture.Quoting + "{\"s\":\"a,b;c\"}\n");

        Assert.AreEqual("s;t;u;v;w;k y;n\n lead;\"q\"\"x\";\"l\nf\";\"c\rr\";;tab\tx;1\n\"a,b;c\";;;;;;\n", written);
    }

    [TestMethod]
    [DataRow(false, "\n", "a,b\n1,2\n3,\n4,5,6\n")]
    [DataRow(true, "\n", "1,2\n3,\n4,5,6\n")]
    [DataRow(false, "\r\n", "a,b\r\n1,2\r\n3,\r\n4,5,6\r\n")]
    public void WriteRecord_FewerOrMoreFields_FillsMissingAndKeepsExtra(bool headerless, string recordSeparator, string expected)
    {
        CsvRecordWriter writer = new(new RecordWriterOptions { RecordSeparator = recordSeparator }, new CsvWriterOptions { HeaderlessOutput = headerless });

        Assert.AreEqual(expected, CsvWriterFixture.Write(writer, CsvWriterFixture.Unsparsify));
    }

    [TestMethod]
    [DataRow("{\"a\":1}\n{}\n{\"a\":2}\n", "a\n1\n\n2\n")]
    [DataRow("{}\n{\"a\":1}\n", "\n\n1\n")]
    public void WriteRecord_EmptyRecord_WritesAnEmptyLineUnderTheSameHeader(string input, string expected)
    {
        Assert.AreEqual(expected, CsvWriterFixture.Write(new CsvRecordWriter(new RecordWriterOptions(), new CsvWriterOptions()), input));
    }

    [TestMethod]
    [DataRow(",", "{\"a\":1,\"b\":2}\n{\"b\":3,\"a\":4}\n", "a,b\n1,2\n", "mlr: CSV schema change: first keys \"a,b\"; current keys \"b,a\"\nmlr: exiting due to data error")]
    [DataRow(";", "{\"a\":1,\"b\":2}\n{\"b\":3,\"a\":4}\n", "a;b\n1;2\n", "mlr: CSV schema change: first keys \"a;b\"; current keys \"b;a\"\nmlr: exiting due to data error")]
    [DataRow(",", "{\"a\":1}\n{}\n{\"b\":2}\n", "a\n1\n\n", "mlr: CSV schema change: first keys \"a\"; current keys \"b\"\nmlr: exiting due to data error")]
    public void WriteRecord_NameChangesUnderTheHeader_ThrowsSchemaChange(string fieldSeparator, string input, string expectedOutput, string expectedError)
    {
        CsvRecordWriter writer = new(new RecordWriterOptions { FieldSeparator = fieldSeparator }, new CsvWriterOptions());
        using StringWriter output = new();
        using StringReader text = new(input);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() =>
        {
            foreach (MillerMap record in new JsonLinesRecordReader(new RecordReaderOptions()).ReadRecords(text, TextWriter.Null))
            {
                writer.WriteRecord(record, output);
            }
        });

        Assert.AreEqual(expectedError, error.Message);
        Assert.AreEqual(expectedOutput, output.ToString());
    }

    /// <summary>Measured with <c>mlr --csv --ifs , --ofs '\xff' cat</c>, which writes the byte as U+00FF and quotes a value holding it.</summary>
    [TestMethod]
    public void WriteRecord_SeparatorOneByteAbove7F_WritesThatCodePoint()
    {
        CsvRecordWriter writer = new(new RecordWriterOptions { FieldSeparator = SeparatorNames.Resolve(@"\xff") }, new CsvWriterOptions());
        using StringWriter output = new();
        using StringReader text = new("{\"a\":\"\u00ff\",\"b\":\"x y\"}");

        writer.WriteRecord(new JsonLinesRecordReader(new RecordReaderOptions()).ReadRecords(text, TextWriter.Null).Single(), output);

        Assert.AreEqual("a\u00ffb\n\"\u00ff\"\u00ffx y\n", output.ToString());
    }

    [TestMethod]
    [DataRow("::", null, "mlr: for CSV, OFS can only be a single character")]
    [DataRow("", null, "mlr: for CSV, OFS can only be a single character")]
    [DataRow("\u00e9", null, "mlr: for CSV, OFS can only be a single character")]
    [DataRow("\u241f", null, "mlr: for CSV, OFS can only be a single character")]
    [DataRow("\uff0c", null, "mlr: for CSV, OFS can only be a single character")]
    [DataRow(null, ";", "mlr: for CSV, ORS must be newline or carriage-return/newline")]
    public void Constructor_BadSeparator_ThrowsMillersMessage(string? fieldSeparator, string? recordSeparator, string expected)
    {
        RecordWriterOptions options = new() { FieldSeparator = fieldSeparator, RecordSeparator = recordSeparator };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => new CsvRecordWriter(options, new CsvWriterOptions()));

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        CsvRecordWriter writer = new(new RecordWriterOptions(), new CsvWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => new CsvRecordWriter(new RecordWriterOptions(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
    }

    [TestMethod]
    public void EndOfStream_WritesNothing()
    {
        CsvRecordWriter writer = new(new RecordWriterOptions(), new CsvWriterOptions());
        using StringWriter output = new();

        writer.EndOfStream(output);

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_WritesQuotedMultiLineJson() =>
        Assert.AreEqual(
            "a,m,r,e,f\n1,\"{\n  \"\"p|q\"\": \"\"│\"\",\n  \"\"y\"\": [\n    1,\n    {\n      \"\"z\"\": 31\n    }\n  ]\n}\",\"[1, \"\"b,c\"\"]\",{},[]\n",
            CollectionFields.Write(new CsvRecordWriter(new RecordWriterOptions(), new CsvWriterOptions())));
}
