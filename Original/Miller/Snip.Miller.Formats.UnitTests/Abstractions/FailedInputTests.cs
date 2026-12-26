using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>What each reader makes of an input that fails while it is read, measured with mlr 6.24.0 on compressed data with a wrong checksum.</summary>
[TestClass]
public sealed class FailedInputTests
{
    private static IRecordReader Reader(string format) => RecordReaderCatalogue.Create(format, new InputFormatSettings());

    private static string Read(IRecordReader reader, string text)
    {
        using StringWriter output = new();
        JsonLinesRecordWriter writer = new(quoteAll: false);
        using FailingReader input = new(text);
        try
        {
            foreach (MillerMap record in reader.ReadRecords(input, TextWriter.Null))
            {
                writer.WriteRecord(record, output);
            }
        }
        catch (Exception exception) when (exception is MillerFormatException or IOException)
        {
            output.Write(exception.Message);
        }

        return output.ToString();
    }

    [TestMethod]
    [DataRow("dkvp", "a=1\na=2")]
    [DataRow("nidx", "1\n2")]
    [DataRow("tsv", "a\n1\n2")]
    [DataRow("csvlite", "a\n1\n2")]
    public void ReadRecords_LineFormat_DropsTheUnterminatedLine(string format, string text)
    {
        string name = format == "nidx" ? "1" : "a";

        Assert.AreEqual($"{{\"{name}\": 1}}\n", Read(Reader(format), text));
    }

    /// <summary>mlr writes empty records without end here (KnownDifferences.txt).</summary>
    [TestMethod]
    [DataRow("a\n1\n2", "{\"a\": 1}\n{\"a\": 2}\n")]
    [DataRow("a\n1\n", "{\"a\": 1}\n")]
    public void ReadRecords_Csv_EndsAsAtTheEndOfTheData(string text, string expected) =>
        Assert.AreEqual(expected, Read(new CsvRecordReader(new RecordReaderOptions(), new CsvReaderOptions()), text));

    /// <summary>The records of the batch in hand are lost, those of whole batches are not.</summary>
    [TestMethod]
    [DataRow(500, "gzip: invalid checksum")]
    [DataRow(1, "{\"a\": 1}\ngzip: invalid checksum")]
    public void ReadRecords_Json_FailsWithTheInput(int recordsPerBatch, string expected) =>
        Assert.AreEqual(expected, Read(new JsonRecordReader(new RecordReaderOptions { RecordsPerBatch = recordsPerBatch }, new JsonListInput()), "{\"a\":1}\n"));

    [TestMethod]
    public void ReadRecords_Yaml_WordsTheFailureAsTheYamlLibraryDoes()
    {
        using StreamReader input = new(new FailingStream());

        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => Reader("yaml").ReadRecords(input, TextWriter.Null).ToList());

        Assert.AreEqual("mlr: yaml: input error: gzip: invalid checksum", exception.Message);
    }

    /// <summary>Fails when it is read, as compressed data with a wrong checksum does at its end.</summary>
    private sealed class FailingStream : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("gzip: invalid checksum");

        public override int Read(Span<byte> buffer) => throw new IOException("gzip: invalid checksum");
    }
}
