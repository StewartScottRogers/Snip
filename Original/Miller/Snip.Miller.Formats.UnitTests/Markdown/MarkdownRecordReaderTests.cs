using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Pprint;

namespace Snip.Miller.Formats.Markdown;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --imd --odkvp [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class MarkdownRecordReaderTests
{
    private const string Table = "| a | b |\n| --- | ---: |\n| 1\\|2 | x\\y |\n|  | 3 |\n\n| z |\n| --- |\n| 9 |\n";
    private const string Repeated = "| a | a |\n| --- | --- |\n| 1 | 2 |\n| 3 |\n| 4 | 5 | 6 |\n";

    [TestMethod]
    public void ReadRecords_Table_SkipsSeparatorsAndUnescapesBars()
    {
        (string records, _) = Run(Table, new RecordReaderOptions(), new TableReaderOptions());

        Assert.AreEqual("a=---,b=---:\na=1|2,b=x\\y\na=,b=3\nz=9\n", records);
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeader_NamesCellsByPosition()
    {
        (string records, _) = Run("a | b\\|c | d\\\\ |\n", new RecordReaderOptions(), new TableReaderOptions { ImplicitHeader = true });

        Assert.AreEqual("1=b|c,2=d\\\\\n", records);
    }

    [TestMethod]
    public void ReadRecords_RaggedRepeatedNames_DedupesAndFills()
    {
        (string records, _) = Run(Repeated, new RecordReaderOptions(), new TableReaderOptions { AllowRaggedInput = true });

        Assert.AreEqual("a=1,a_2=2\na=3,a_2=\na=4,a_2=5,3=6\n", records);
    }

    [TestMethod]
    public void ReadRecords_RaggedNoDedupe_OverwritesRepeatedNames()
    {
        (string records, _) = Run(Repeated, new RecordReaderOptions { DedupeFieldNames = false }, new TableReaderOptions { AllowRaggedInput = true });

        Assert.AreEqual("a=2\na=\na=5,3=6\n", records);
    }

    [TestMethod]
    public void ReadRecords_ShortRow_ThrowsAfterEarlierRecords()
    {
        MarkdownRecordReader reader = new(new RecordReaderOptions(), new TableReaderOptions { FileName = "m2.txt" });
        using StringReader input = new(Repeated);
        using IEnumerator<Records.MillerMap> records = reader.ReadRecords(input, TextWriter.Null).GetEnumerator();

        Assert.IsTrue(records.MoveNext());
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => records.MoveNext());
        Assert.AreEqual("mlr: Markdown header/data length mismatch 2 != 1 at filename m2.txt line 4", exception.Message);
    }

    [TestMethod]
    public void Constructor_NullTable_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new MarkdownRecordReader(new RecordReaderOptions(), null!));

    private static (string Records, string Comments) Run(string input, RecordReaderOptions options, TableReaderOptions table) =>
        RoundTrip.Run(new MarkdownRecordReader(options, table), new DkvpRecordWriter(new RecordWriterOptions()), input);
}
