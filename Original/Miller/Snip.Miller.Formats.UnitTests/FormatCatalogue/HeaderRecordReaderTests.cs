using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.Tsv;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>The header each record is read under. Measured with mlr 6.24.0: the fields <c>cut -f nosuch then unsparsify --from-header</c> gives each record.</summary>
[TestClass]
public sealed class HeaderRecordReaderTests
{
    [TestMethod]
    [DataRow("csv", "a,b\n1,2\n3,4\n", "a b|a b", "a b")]
    [DataRow("csv", "a,a,b\n1,2,3\n", "a a_2 b", "a a_2 b")]
    [DataRow("csv", "a,b\n", "", "a b")]
    [DataRow("csv", "", "", null)]
    [DataRow("csvlite", "a,b\n1,2\n\nc\n3\n\ne\n", "a b|c", "e")]
    [DataRow("csvlite", "a,b\n1,2\n\n\n", "a b", "a b")]
    [DataRow("tsv", "a\\tz\tb\n1\t2\n", "a\\tz b", "a\\tz b")]
    [DataRow("pprint", "a b\n1 2\n\nc a c\n3 4 5\n", "a b|c a c_2", "c a c_2")]
    [DataRow("markdown", "| a | b |\n| --- | --- |\n| 1 | 2 |\n", "a b", "a b")]
    [DataRow("box", "│ a │ b │\n│ 1 │ 2 │\n", "a b", "a b")]
    public void ReadRecords_EachRecord_HasTheHeaderItWasReadUnder(string formatName, string input, string expected, string? atTheEnd) =>
        Assert.AreEqual((expected, atTheEnd), Read(RecordReaderCatalogue.Create(formatName, new InputFormatSettings()), input));

    [TestMethod]
    [DataRow("csv", "a,b\n1,2\n")]
    [DataRow("csvlite", "a,b\n1,2\n")]
    [DataRow("tsv", "a\tb\n1\t2\n")]
    [DataRow("pprint", "a b\n1 2\n")]
    public void ReadRecords_ImplicitHeader_IsThePositions(string formatName, string input)
    {
        IRecordReader reader = formatName switch
        {
            "csv" => new CsvRecordReader(new RecordReaderOptions(), new CsvReaderOptions { ImplicitHeader = true }),
            "csvlite" => new CsvLiteRecordReader(new RecordReaderOptions(), new CsvReaderOptions { ImplicitHeader = true }),
            "tsv" => new TsvRecordReader(new RecordReaderOptions(), new TsvInputOptions { ImplicitHeader = true }),
            _ => new PprintRecordReader(new RecordReaderOptions(), new TableReaderOptions { ImplicitHeader = true }, barredInput: false),
        };

        Assert.AreEqual(("1 2|1 2", "1 2"), Read(reader, input));
    }

    /// <summary>The names as the records have them: without suffixes a repeated name is one field.</summary>
    [TestMethod]
    public void ReadRecords_RepeatedNamesKept_AreOneName() =>
        Assert.AreEqual(("a b", "a b"), Read(new CsvRecordReader(new RecordReaderOptions { DedupeFieldNames = false }, new CsvReaderOptions()), "a,a,b\n1,2,3\n"));

    [TestMethod]
    public void ReadRecords_SameHeaderAgain_IsTheSameList()
    {
        CsvLiteRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions());
        List<IReadOnlyList<string>?> headers = [];
        foreach (MillerMap _ in reader.ReadRecords(new StringReader("a,a\n1,2\n3,4\n\na,a\n5,6\n\na,b\n7,8\n"), TextWriter.Null))
        {
            headers.Add(reader.HeaderFieldNames);
        }

        Assert.HasCount(4, headers);
        Assert.AreSame(headers[0], headers[1]);
        Assert.AreSame(headers[0], headers[2]);
        Assert.AreNotSame(headers[0], headers[3]);
    }

    private static (string EachRecord, string? AtTheEnd) Read(IRecordReader reader, string input)
    {
        IHeaderRecordReader headed = (IHeaderRecordReader)reader;
        List<string> headers = [];
        Assert.IsNull(headed.HeaderFieldNames);
        foreach (MillerMap _ in reader.ReadRecords(new StringReader(input), TextWriter.Null))
        {
            headers.Add(string.Join(' ', headed.HeaderFieldNames!));
        }

        return (string.Join('|', headers), headed.HeaderFieldNames is null ? null : string.Join(' ', headed.HeaderFieldNames));
    }
}
