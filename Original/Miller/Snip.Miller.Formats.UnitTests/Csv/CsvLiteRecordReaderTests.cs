using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;

namespace Snip.Miller.Formats.Csv;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --icsvlite --ojsonl [flags] cat</c>, or <c>--csvlite</c> where the output is CSV-lite.</summary>
[TestClass]
public sealed class CsvLiteRecordReaderTests
{
    /// <summary>mlr's CSV-lite reader takes no notice of <c>skip-trivial-records</c> (measured).</summary>
    [TestMethod]
    public void ReadRecords_SkipTrivialLines_StillFailsAtAnEmptyLineOfAnotherLength()
    {
        CsvLiteRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions { SkipTrivialLines = true });

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(new StringReader("a,b\n,,\n"), TextWriter.Null).ToList());

        Assert.AreEqual("mlr: CSV header/data length mismatch 2 != 3 at filename (stdin) line 2", error.Message);
    }

    [TestMethod]
    [DataRow("a,b\n1,2\n\nc,d,e\n3,4,5\n", "{\"a\": 1, \"b\": 2}\n{\"c\": 3, \"d\": 4, \"e\": 5}\n")]
    [DataRow("a,b\n1,2\n\n\nc\n3\n", "{\"a\": 1, \"b\": 2}\n{\"c\": 3}\n")]
    [DataRow("\"a b\",c\n1,2\n", "{\"\\\"a b\\\"\": 1, \"c\": 2}\n")]
    [DataRow("a,b\n\"x\"\"y\",2\n", "{\"a\": \"\\\"x\\\"\\\"y\\\"\", \"b\": 2}\n")]
    [DataRow("\ufeffa,b\r\n1,2\r\n", "{\"a\": 1, \"b\": 2}\n")]
    [DataRow("a,b\n1,2\r", "{\"a\": 1, \"b\": \"2\\r\"}\n")]
    [DataRow("a,,c,a\n1,2,3,4\n", "{\"a\": 1, \"\": 2, \"c\": 3, \"a_2\": 4}\n")]
    [DataRow("a,b\n", "")]
    public void ReadRecords_Blocks_ReadsEachWithItsHeader(string input, string expected)
    {
        Assert.AreEqual(expected, ReadAsJsonLines(new RecordReaderOptions(), new CsvReaderOptions(), input));
    }

    [TestMethod]
    public void ReadRecords_Ragged_FillsMissingFieldsWithEmptyAndNamesExtraOnesByPosition()
    {
        (string records, _) = RoundTrip.Run(
            new CsvLiteRecordReader(new RecordReaderOptions(), new CsvReaderOptions { AllowRaggedInput = true }),
            new CsvLiteRecordWriter(new RecordWriterOptions(), new CsvWriterOptions()),
            "a,b,c\n1,2\n3,4,5,6\n");

        Assert.AreEqual("a,b,c\n1,2,\n\na,b,c,4\n3,4,5,6\n", records);
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeaderAndRagged_NamesEveryFieldByPosition()
    {
        string records = ReadAsJsonLines(new RecordReaderOptions(), new CsvReaderOptions { ImplicitHeader = true, AllowRaggedInput = true }, "a,b,c\n1,2\n3,4,5,6\n");

        Assert.AreEqual("{\"1\": \"a\", \"2\": \"b\", \"3\": \"c\"}\n{\"1\": 1, \"2\": 2, \"3\": \"\"}\n{\"1\": 3, \"2\": 4, \"3\": 5, \"4\": 6}\n", records);
    }

    [TestMethod]
    [DataRow("a,b\n1,2,3\n", false, CommentHandling.None, "mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv line 2")]
    [DataRow("a,b\n1,2,3\n", true, CommentHandling.None, "mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv line 2")]
    [DataRow("#c\na,b\n1,2,3\n", false, CommentHandling.Skip, "mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv line 3")]
    [DataRow("\"x,y\",2\n3,4\n", false, CommentHandling.None, "mlr: CSV header/data length mismatch 3 != 2 at filename rag.csv line 2")]
    public void ReadRecords_LengthMismatch_ThrowsMillersMessage(string input, bool implicitHeader, CommentHandling comments, string expected)
    {
        CsvLiteRecordReader reader = new(new RecordReaderOptions { Comments = comments }, new CsvReaderOptions { ImplicitHeader = implicitHeader });
        using StringReader text = new(input);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(text, TextWriter.Null, "rag.csv").ToList());

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    public void ReadRecords_StandardInput_NamesItInTheError()
    {
        CsvLiteRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions());
        using StringReader text = new("a\n1,2\n");

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(text, TextWriter.Null).ToList());

        Assert.AreEqual("mlr: CSV header/data length mismatch 1 != 2 at filename (stdin) line 2", error.Message);
    }

    [TestMethod]
    [DataRow("::", null, false, "a::b\n1::2\n", "{\"a\": 1, \"b\": 2}\n")]
    [DataRow(null, ";", true, "a,,b;1,,,2;", "{\"a\": 1, \"b\": 2}\n")]
    public void ReadRecords_Separators_SplitsAtThem(string? fieldSeparator, string? recordSeparator, bool repeat, string input, string expected)
    {
        RecordReaderOptions options = new() { FieldSeparator = fieldSeparator, RecordSeparator = recordSeparator, AllowRepeatFieldSeparator = repeat ? true : null };

        Assert.AreEqual(expected, ReadAsJsonLines(options, new CsvReaderOptions(), input));
    }

    [TestMethod]
    [DataRow(CommentHandling.Pass, "#hello\n#x\n#end\n")]
    [DataRow(CommentHandling.Skip, "")]
    public void ReadRecords_Comments_PassesOrSkipsThem(CommentHandling comments, string expectedComments)
    {
        CsvLiteRecordReader reader = new(new RecordReaderOptions { Comments = comments }, new CsvReaderOptions());

        (string records, string passed) = RoundTrip.Run(reader, new JsonLinesRecordWriter(false), "#hello\na,b\n1,2\n#x\n3,4\n#end");

        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", records);
        Assert.AreEqual(expectedComments, passed);
    }

    /// <summary>Measured with <c>--pass-comments-with //</c> and <c>--skip-comments-with //</c>: CSV-lite takes the prefix CSV refuses.</summary>
    [TestMethod]
    [DataRow(CommentHandling.Pass, "//hello\n")]
    [DataRow(CommentHandling.Skip, "")]
    public void ReadRecords_CommentPrefixOfTwoCharacters_IsAccepted(CommentHandling handling, string expectedComments)
    {
        CsvLiteRecordReader reader = new(new RecordReaderOptions { Comments = handling, CommentPrefix = "//" }, new CsvReaderOptions());

        (string records, string comments) = RoundTrip.Run(reader, new JsonLinesRecordWriter(false), "//hello\na,b\n1,2\n");

        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n", records);
        Assert.AreEqual(expectedComments, comments);
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        CsvLiteRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions());
        using StringReader text = new(string.Empty);

        Assert.ThrowsExactly<ArgumentNullException>(() => new CsvLiteRecordReader(new RecordReaderOptions(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(text, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(text, TextWriter.Null, null!));
    }

    private static string ReadAsJsonLines(RecordReaderOptions options, CsvReaderOptions csvOptions, string input)
    {
        (string records, _) = RoundTrip.Run(new CsvLiteRecordReader(options, csvOptions), new JsonLinesRecordWriter(false), input);
        return records;
    }
}
