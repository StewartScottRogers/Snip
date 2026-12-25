using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Tsv;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --itsv --odkvp [flags] cat</c> on the same input, saved as the file the error message names.</summary>
[TestClass]
public sealed class TsvRecordReaderTests
{
    private const string Mixed = "a\ta\tb\r\n1\t\tx\\ty\\nz\\r\\\\w\\q\\\n#c\n\n0x1F\t-2.50\tabc\n";

    [TestMethod]
    public void ReadRecords_Mismatch_FailsWithMillersMessageAfterEarlierRecords()
    {
        using StringWriter output = new();
        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => Read(Mixed, new RecordReaderOptions(), new TsvInputOptions(), output, "f1.tsv"));

        Assert.AreEqual("mlr: TSV header/data length mismatch 3 != 1 at filename f1.tsv line 3", error.Message);
        Assert.AreEqual("a=1,a_2=,b=x\ty\nz\r\\w\\q\\\n", output.ToString());
    }

    [TestMethod]
    public void ReadRecords_StandardInput_NamesStdinInMismatch()
    {
        TsvRecordReader reader = new(new RecordReaderOptions(), new TsvInputOptions());
        using StringReader input = new("a\tb\tc\n1\t2\t3\n4\t5\n");

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(input, TextWriter.Null).ToList());

        Assert.AreEqual("mlr: TSV header/data length mismatch 3 != 2 at filename (stdin) line 3", error.Message);
    }

    [TestMethod]
    public void ReadRecords_Ragged_FillsShortLinesAndNamesExtrasByPosition()
    {
        using StringWriter output = new();
        Read(Mixed, new RecordReaderOptions(), new TsvInputOptions { AllowRaggedInput = true }, output, "f1.tsv");

        Assert.AreEqual("a=1,a_2=,b=x\ty\nz\r\\w\\q\\\na=#c,a_2=,b=\na=,a_2=,b=\na=0x1F,a_2=-2.50,b=abc\n", output.ToString());
    }

    [TestMethod]
    public void ReadRecords_RaggedLongLine_NamesExtraFieldsByPosition()
    {
        using StringWriter output = new();
        Read("a\tb\tc\n1\t2\t3\n4\t5\t6\t7\n", new RecordReaderOptions(), new TsvInputOptions { AllowRaggedInput = true }, output, "long.tsv");

        Assert.AreEqual("a=1,b=2,c=3\na=4,b=5,c=6,4=7\n", output.ToString());
    }

    [TestMethod]
    public void ReadRecords_PassComments_SendsCommentsOutAndCountsTheirLines()
    {
        using StringWriter output = new();
        using StringWriter comments = new();
        TsvRecordReader reader = new(new RecordReaderOptions { Comments = CommentHandling.Pass }, new TsvInputOptions());

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => Write(reader.ReadRecords(new StringReader("#c1\na\tb\n#c2\n1\t2\n3\n"), comments, "cmt.tsv"), output));

        Assert.AreEqual("mlr: TSV header/data length mismatch 2 != 1 at filename cmt.tsv line 5", error.Message);
        Assert.AreEqual("a=1,b=2\n", output.ToString());
        Assert.AreEqual("#c1\n#c2\n", comments.ToString());
    }

    [TestMethod]
    public void ReadRecords_SkipCommentsWithRagged_DropsCommentLines()
    {
        using StringWriter output = new();
        using StringWriter comments = new();
        Read(Mixed, new RecordReaderOptions { Comments = CommentHandling.Skip }, new TsvInputOptions { AllowRaggedInput = true }, output, "f1.tsv", comments);

        Assert.AreEqual("a=1,a_2=,b=x\ty\nz\r\\w\\q\\\na=,a_2=,b=\na=0x1F,a_2=-2.50,b=abc\n", output.ToString());
        Assert.AreEqual(string.Empty, comments.ToString());
    }

    /// <summary>Measured with <c>--pass-comments-with //</c> and <c>--skip-comments-with //</c>: TSV takes the prefix CSV refuses.</summary>
    [TestMethod]
    [DataRow(CommentHandling.Pass, "//hello\n")]
    [DataRow(CommentHandling.Skip, "")]
    public void ReadRecords_CommentPrefixOfTwoCharacters_IsAccepted(CommentHandling handling, string expectedComments)
    {
        using StringWriter output = new();
        using StringWriter comments = new();
        Read("//hello\na\tb\n1\t2\n", new RecordReaderOptions { Comments = handling, CommentPrefix = "//" }, new TsvInputOptions(), output, "sl.tsv", comments);

        Assert.AreEqual("a=1,b=2\n", output.ToString());
        Assert.AreEqual(expectedComments, comments.ToString());
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeader_NamesFieldsByPositionAndSkipsEmptyLines()
    {
        using StringWriter output = new();
        Read(Mixed, new RecordReaderOptions { Comments = CommentHandling.Skip }, new TsvInputOptions { ImplicitHeader = true, AllowRaggedInput = true }, output, "f1.tsv");

        Assert.AreEqual("1=a,2=a,3=b\n1=1,2=,3=x\ty\nz\r\\w\\q\\\n1=0x1F,2=-2.50,3=abc\n", output.ToString());
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeaderShortLine_FailsAgainstFirstLineWidth()
    {
        using StringWriter output = new();
        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => Read("a\tb\tc\n1\t2\t3\n4\t5\n", new RecordReaderOptions(), new TsvInputOptions { ImplicitHeader = true }, output, "short.tsv"));

        Assert.AreEqual("mlr: TSV header/data length mismatch 3 != 2 at filename short.tsv line 3", error.Message);
        Assert.AreEqual("1=a,2=b,3=c\n1=1,2=2,3=3\n", output.ToString());
    }

    [TestMethod]
    [DataRow("a\tb\n1\t2\n\n3\t4\n", "a=1,b=2\na=3,b=4\n", DisplayName = "an empty line")]
    [DataRow("a\tb\r\n1\t2\r\n\t\t\r\n3\t4\r\n\r\n", "a=1,b=2\na=3,b=4\n", DisplayName = "carriage returns")]
    [DataRow("a\tb\n\t\n", "a=,b=\n", DisplayName = "a line as long as the header is a record")]
    [DataRow("\n\t\n", "", DisplayName = "an empty header line")]
    public void ReadRecords_SkipTrivialLines_PassesOverEmptyFieldsOfAnotherLength(string input, string expected)
    {
        using StringWriter output = new();
        Read(input, new RecordReaderOptions(), new TsvInputOptions { SkipTrivialLines = true }, output, "t.tsv");

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    [DataRow("a\tb\n\n1\n", false, "mlr: TSV header/data length mismatch 2 != 1 at filename t.tsv line 3", DisplayName = "a short line")]
    [DataRow("a\tb\n\t\t \n", false, "mlr: TSV header/data length mismatch 2 != 3 at filename t.tsv line 2", DisplayName = "a space")]
    [DataRow("a\tb\n\t\t\n", true, "mlr: TSV header/data length mismatch 2 != 3 at filename t.tsv line 2", DisplayName = "an implicit header")]
    public void ReadRecords_SkipTrivialLines_FailsWhereMlrDoes(string input, bool implicitHeader, string expected)
    {
        using StringWriter output = new();
        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(
            () => Read(input, new RecordReaderOptions(), new TsvInputOptions { SkipTrivialLines = true, ImplicitHeader = implicitHeader }, output, "t.tsv"));

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    public void ReadRecords_SkipTrivialLinesWithRagged_ReadsThemAsRecords()
    {
        using StringWriter output = new();
        Read("a\tb\n\n\t\t\n", new RecordReaderOptions(), new TsvInputOptions { SkipTrivialLines = true, AllowRaggedInput = true }, output, "t.tsv");

        Assert.AreEqual("a=,b=\na=,b=,3=\n", output.ToString());
    }

    /// <summary>mlr drops one mark, before it looks at the line, and only from the start of the input.</summary>
    [TestMethod]
    [DataRow("\uFEFFa\tb\n1\t2\n", false, "a=1,b=2\n", DisplayName = "header")]
    [DataRow("\uFEFFa\tb\r\n1\t2\r\n", true, "1=a,2=b\n1=1,2=2\n", DisplayName = "implicit header")]
    [DataRow("\uFEFF\uFEFFa\tb\n1\t2\n", false, "\uFEFFa=1,b=2\n", DisplayName = "two marks")]
    [DataRow("a\tb\n\uFEFF1\t2\n", false, "a=\uFEFF1,b=2\n", DisplayName = "on the second line")]
    [DataRow("\uFEFF#c\na\tb\n1\t2\n", false, "a=1,b=2\n", DisplayName = "before a comment")]
    [DataRow("\uFEFF", true, "", DisplayName = "alone, implicit header")]
    [DataRow("\uFEFF", false, "", DisplayName = "alone")]
    [DataRow("\uFEFF\na\tb\n", true, "1=a,2=b\n", DisplayName = "before an empty line")]
    public void ReadRecords_ByteOrderMark_IsDroppedOnceFromTheFirstLine(string input, bool implicitHeader, string expected)
    {
        using StringWriter output = new();
        Read(input, new RecordReaderOptions { Comments = CommentHandling.Skip }, new TsvInputOptions { ImplicitHeader = implicitHeader }, output, "bom.tsv");

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    [DataRow("a\tb\n\nx\ty\tz\n1\t2\t3\n\n", false, "1=a,2=b\n1=x,2=y,3=z\n1=1,2=2,3=3\n")]
    [DataRow("a\tb\n1\n\n1\n", true, "1=a,2=b\n1=1,2=\n1=1\n", DisplayName = "ragged")]
    public void ReadRecords_ImplicitHeaderAndEmptyLine_StartsANewHeader(string input, bool ragged, string expected)
    {
        using StringWriter output = new();
        Read(input, new RecordReaderOptions(), new TsvInputOptions { ImplicitHeader = true, AllowRaggedInput = ragged }, output, "blocks.tsv");

        Assert.AreEqual(expected, output.ToString());
    }

    /// <summary>Measured: <c>count then unsparsify --from-header</c> fills from the last block's header.</summary>
    [TestMethod]
    public void ReadRecords_ImplicitHeaderAndEmptyLine_GivesEachRecordItsBlocksHeader()
    {
        TsvRecordReader reader = new(new RecordReaderOptions(), new TsvInputOptions { ImplicitHeader = true });
        List<int?> widths = [];
        foreach (MillerMap _ in reader.ReadRecords(new StringReader("a\tb\n\nx\ty\tz\n\n"), TextWriter.Null))
        {
            widths.Add(reader.HeaderFieldNames?.Count);
        }

        CollectionAssert.AreEqual(new int?[] { 2, 3 }, widths);
        Assert.HasCount(3, reader.HeaderFieldNames!);
    }

    [TestMethod]
    public void ReadRecords_EmptyHeaderLine_HasNoFieldsSoEmptyLinesAreEmptyRecords()
    {
        using StringWriter output = new();
        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => Read("\n\na\tb\n", new RecordReaderOptions(), new TsvInputOptions(), output, "ib2.tsv"));

        Assert.AreEqual("mlr: TSV header/data length mismatch 0 != 2 at filename ib2.tsv line 3", error.Message);
        Assert.AreEqual("\n", output.ToString());
    }

    [TestMethod]
    public void ReadRecords_HeaderOnlyOrEmpty_ReadsNoRecords()
    {
        using StringWriter output = new();
        Read("a\tb\n", new RecordReaderOptions(), new TsvInputOptions(), output, "hdronly.tsv");
        Read(string.Empty, new RecordReaderOptions(), new TsvInputOptions(), output, "emptyf.tsv");

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void ReadRecords_HeaderEscapes_KeepsHeaderAsWritten()
    {
        using StringWriter output = new();
        Read("a\\tx\tb\n1\t2\n", new RecordReaderOptions(), new TsvInputOptions(), output, "hdresc.tsv");

        Assert.AreEqual("a\\tx=1,b=2\n", output.ToString());
    }

    [TestMethod]
    public void ReadRecords_RepeatedTabs_CountAsOneAndLeadingTabsAreDropped()
    {
        using StringWriter output = new();
        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => Read("\t\tb\n1\t\t2\n", new RecordReaderOptions { AllowRepeatFieldSeparator = true }, new TsvInputOptions(), output, "lead.tsv"));

        Assert.AreEqual("mlr: TSV header/data length mismatch 1 != 2 at filename lead.tsv line 2", error.Message);
    }

    [TestMethod]
    public void Constructor_AlteredSeparators_FailsAsMillerDoes()
    {
        TsvInputOptions tsv = new();

        Assert.AreEqual("mlr: for TSV, IFS cannot be altered", Assert.ThrowsExactly<MillerFormatException>(() => new TsvRecordReader(new RecordReaderOptions { FieldSeparator = "," }, tsv)).Message);
        Assert.AreEqual("mlr: for TSV, IFS cannot be altered", Assert.ThrowsExactly<MillerFormatException>(() => new TsvRecordReader(new RecordReaderOptions { FieldSeparatorRegex = "\t+" }, tsv)).Message);
        Assert.AreEqual("mlr: for TSV, IRS cannot be altered; LF vs CR/LF is autodetected", Assert.ThrowsExactly<MillerFormatException>(() => new TsvRecordReader(new RecordReaderOptions { RecordSeparator = ";" }, tsv)).Message);
    }

    [TestMethod]
    public void Constructor_TabAndLineEndings_AreAccepted()
    {
        using StringWriter output = new();
        Read("a\tb\r\n1\t2\r\n", new RecordReaderOptions { FieldSeparator = "\t", RecordSeparator = "\r\n" }, new TsvInputOptions(), output, "crlf.tsv");

        Assert.AreEqual("a=1,b=2\n", output.ToString());
    }

    [TestMethod]
    public void Constructor_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new TsvRecordReader(null!, new TsvInputOptions()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new TsvRecordReader(new RecordReaderOptions(), null!));
    }

    [TestMethod]
    public void ReadRecords_NullArguments_Throw()
    {
        TsvRecordReader reader = new(new RecordReaderOptions(), new TsvInputOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(null!, TextWriter.Null, "f"));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(TextReader.Null, null!, "f"));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(TextReader.Null, TextWriter.Null, null!));
    }

    private static void Read(string input, RecordReaderOptions options, TsvInputOptions tsvOptions, StringWriter output, string fileName, TextWriter? comments = null)
    {
        TsvRecordReader reader = new(options, tsvOptions);
        Write(reader.ReadRecords(new StringReader(input), comments ?? TextWriter.Null, fileName), output);
    }

    private static void Write(IEnumerable<MillerMap> records, StringWriter output)
    {
        DkvpRecordWriter writer = new(new RecordWriterOptions());
        foreach (MillerMap record in records)
        {
            writer.WriteRecord(record, output);
        }
    }
}
