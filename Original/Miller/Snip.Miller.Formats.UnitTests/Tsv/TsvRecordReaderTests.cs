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
