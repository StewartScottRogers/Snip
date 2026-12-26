using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>What the readers of formats with a header line lose at a row they cannot read, as measured with mlr 6.24.0: the rest of its batch of lines.</summary>
[TestClass]
public sealed class LineBatchesTests
{
    private const string Csv = "a,b\n1,2\n3\n4,5\n6,7\n8\n9,10\n";

    [TestMethod]
    [DataRow("csv", 500, "1", "row 3")]
    [DataRow("csv", 3, "1 4 6 9", "row 3|row 6")]
    [DataRow("csv", 2, "1 6 9", "row 3|row 5")]
    [DataRow("csv", 1, "1 4 6 9", "row 3|row 6")]
    [DataRow("csvlite", 500, "1", "line 3")]
    [DataRow("csvlite", 2, "1 6 9", "line 3|line 5")]
    [DataRow("tsv", 2, "1 6 9", "line 3|line 5")]
    [DataRow("pprint", 2, "1 6 9", "line 3|line 5")]
    public void ReadRecords_WrongRows_LoseTheRestOfTheirBatches(string format, int batchSize, string expected, string expectedErrors)
    {
        string separator = format switch { "tsv" => "\t", "pprint" => " ", _ => "," };

        (string records, List<string> errors) = Read(format, Csv.Replace(",", separator, StringComparison.Ordinal), batchSize);

        Assert.AreEqual(expected, records);
        string[] places = expectedErrors.Split('|');
        Assert.HasCount(places.Length, errors);
        for (int index = 0; index < places.Length; index++)
        {
            StringAssert.EndsWith(errors[index], places[index]);
        }
    }

    /// <summary>The columns could not be worked out from the line, so each batch tries again.</summary>
    [TestMethod]
    public void ReadRecords_FixedWidthColumnsAreWrong_IsAnErrorOfEachBatch()
    {
        List<string> errors = [];
        IRecordReader reader = RecordReaderCatalogue.Create("pprint", Settings(1, errors) with { FixedWidthColumns = new FixedWidthColumns("widths:0") });

        Assert.IsEmpty(reader.ReadRecords(new StringReader("a b\n1 2\n"), TextWriter.Null).ToArray());

        CollectionAssert.AreEqual(new[] { "mlr: not a positive width: 0", "mlr: not a positive width: 0" }, errors);
    }

    /// <summary>A batch counts each comment as a line, and a lost comment is not passed on.</summary>
    [TestMethod]
    [DataRow("csv", 4, "1 8", "#c1\n#c2\n")]
    [DataRow("csv", 3, "1 6 8", "#c1\n#c2\n#c3\n")]
    [DataRow("csvlite", 4, "1 8", "#c1\n#c2\n")]
    public void ReadRecords_CommentsAmongWrongRows_CountAsLines(string format, int batchSize, string expected, string expectedComments)
    {
        using StringWriter comments = new();
        InputFormatSettings settings = Settings(batchSize, []);
        IRecordReader reader = RecordReaderCatalogue.Create(format, settings with { Reader = settings.Reader with { Comments = CommentHandling.Pass } });

        string records = FirstFields(reader.ReadRecords(new StringReader("a,b\n#c1\n#c2\n1,2\n3\n4,5\n#c3\n6,7\n8,9\n"), comments));

        Assert.AreEqual((expected, expectedComments), (records, comments.ToString()));
    }

    /// <summary>An empty line that is lost starts no new header, and lost lines are not numbered.</summary>
    [TestMethod]
    [DataRow(3, "6", "2 != 1 at filename (stdin) line 3")]
    [DataRow(2, "3", "1 != 2 at filename (stdin) line 7")]
    public void ReadRecords_EmptyLineAfterAWrongRow_CountsOnlyWhenItIsRead(int batchSize, string expected, string expectedLastError)
    {
        (string records, List<string> errors) = Read("csvlite", "a,b\n1\n\nc\n3\n4,5\n6,7\n", batchSize);

        Assert.AreEqual(expected, records);
        StringAssert.EndsWith(errors[^1], expectedLastError);
    }

    [TestMethod]
    public void ReadRecords_LargestBatchSize_NeedsNoRoomForIt()
    {
        long before = GC.GetAllocatedBytesForCurrentThread();

        (string records, _) = Read("csv", Csv, long.MaxValue);

        Assert.AreEqual("1", records);
        Assert.IsLessThan(10_000_000L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>mlr splits a batch into rows before it looks at their lengths, so in one batch the wrong length is the error it reports.</summary>
    [TestMethod]
    [DataRow("a,b\n1\n2,3\n\"x\"y,4\n5,6\n", 500, "", null)]
    [DataRow("a,b\n1\n2,3\n\"x\"y,4\n5,6\n", 1, "2", "mlr: parse error on line 4, column 3: extraneous or missing \" in quoted-field")]
    [DataRow("a,b\n2,3\n\"x\"y,4\n5,6\n", 500, "2", "mlr: parse error on line 3, column 3: extraneous or missing \" in quoted-field")]
    public void ReadRecords_QuoteThatDoesNotParse_EndsTheInput(string input, long batchSize, string expected, string? expectedError)
    {
        List<string> records = [];
        string? error = null;
        try
        {
            foreach (MillerMap record in RecordReaderCatalogue.Create("csv", Settings(batchSize, [])).ReadRecords(new StringReader(input), TextWriter.Null))
            {
                records.Add(FirstFields([record]));
            }
        }
        catch (MillerFormatException exception)
        {
            error = exception.Message;
        }

        Assert.AreEqual((expected, expectedError), (string.Join(' ', records), error));
    }

    [TestMethod]
    public void ReadRecords_AnswerIsNotToGoOn_ThrowsTheError()
    {
        RecordReaderOptions options = new() { RecordsPerBatch = 1, GoesOnAfterRowError = _ => false };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(
            () => new CsvRecordReader(options, new CsvReaderOptions()).ReadRecords(new StringReader(Csv), TextWriter.Null).ToArray());

        Assert.AreEqual("mlr: CSV header/data length mismatch 2 != 1 at filename (stdin) row 3", error.Message);
    }

    [TestMethod]
    public void ReadRecords_ErrorThatStopsTheRunAtOnce_IsNotGoneOnAfter()
    {
        List<string> errors = [];
        RecordReaderOptions options = Settings(1, errors).Reader with { Comments = CommentHandling.Pass };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(
            () => new CsvRecordReader(options, new CsvReaderOptions()).ReadRecords(new StringReader("a,b\n\"#x\",2\n1,2\n"), TextWriter.Null).ToArray());

        Assert.IsTrue(error.StopsTheRunAtOnce);
        Assert.IsEmpty(errors);
    }

    private static InputFormatSettings Settings(long batchSize, List<string> errors) => new()
    {
        Reader = new RecordReaderOptions
        {
            RecordsPerBatch = batchSize,
            GoesOnAfterRowError = error =>
            {
                errors.Add(error.Message);
                return true;
            },
        },
    };

    private static (string Records, List<string> Errors) Read(string format, string input, long batchSize)
    {
        List<string> errors = [];
        IRecordReader reader = RecordReaderCatalogue.Create(format, Settings(batchSize, errors));
        return (FirstFields(reader.ReadRecords(new StringReader(input), TextWriter.Null)), errors);
    }

    private static string FirstFields(IEnumerable<MillerMap> records) =>
        string.Join(' ', records.Select(record => record.Get(record.Names.First()).OutputText));
}
