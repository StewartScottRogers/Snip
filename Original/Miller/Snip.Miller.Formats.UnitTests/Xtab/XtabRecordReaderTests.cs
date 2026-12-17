using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;

namespace Snip.Miller.Formats.Xtab;

/// <summary>Each expected output was measured with mlr 6.24.0 (<c>--ixtab --odkvp</c>).</summary>
[TestClass]
public sealed class XtabRecordReaderTests
{
    [TestMethod]
    public void ReadRecords_Stanzas_SplitsAtRunsOfSpacesAndBlankLines()
    {
        Assert.AreEqual(
            "x=1,yy=2,zzz=\nabc=3.5,=lead\n",
            ReadAsDkvp(new RecordReaderOptions(), "x 1\nyy  2\nzzz\n\n\n\nabc 3.5\n   lead\n"));
    }

    [TestMethod]
    public void ReadRecords_CarriageReturnLineFeeds_DropsCarriageReturns()
    {
        Assert.AreEqual("a=1,b=2\nc=3\n", ReadAsDkvp(new RecordReaderOptions(), "a 1\r\nb 2\r\n\r\nc 3"));
    }

    [TestMethod]
    public void ReadRecords_LeadingAndTrailingBlankLines_AreIgnored()
    {
        Assert.AreEqual("k=v\nm=n  o\n", ReadAsDkvp(new RecordReaderOptions(), "\n\n\nk v\n\n\n\nm  n  o\n\n\n"));
    }

    [TestMethod]
    public void ReadRecords_PassComments_WritesEachStanzasCommentsBeforeItsRecord()
    {
        (string records, string comments) = RoundTrip.Run(
            new XtabRecordReader(new RecordReaderOptions { Comments = CommentHandling.Pass }),
            new DkvpRecordWriter(new RecordWriterOptions()),
            "a 1\n#c1\nb 2\n\n#c2\n\nc 3\n#c3\n");

        Assert.AreEqual("a=1,b=2\nc=3\n", records);
        Assert.AreEqual("#c1\n#c2\n#c3\n", comments);
    }

    [TestMethod]
    public void ReadRecords_PassCommentsWithIfs_EndsCommentsWithIfs()
    {
        (string records, string comments) = RoundTrip.Run(
            new XtabRecordReader(new RecordReaderOptions { Comments = CommentHandling.Pass, FieldSeparator = ";" }),
            new DkvpRecordWriter(new RecordWriterOptions()),
            "#x;a 1;;b 2");

        Assert.AreEqual("a=1\nb=2\n", records);
        Assert.AreEqual("#x;", comments);
    }

    [TestMethod]
    public void ReadRecords_OnlyComments_PassesThemWithoutRecords()
    {
        (string records, string comments) = RoundTrip.Run(
            new XtabRecordReader(new RecordReaderOptions { Comments = CommentHandling.Pass }),
            new DkvpRecordWriter(new RecordWriterOptions()),
            "#only\n");

        Assert.AreEqual(string.Empty, records);
        Assert.AreEqual("#only\n", comments);
    }

    [TestMethod]
    public void ReadRecords_SkipComments_DropsThem()
    {
        Assert.AreEqual(
            "a=1,b=2\nc=3\n",
            ReadAsDkvp(new RecordReaderOptions { Comments = CommentHandling.Skip }, "a 1\n#c1\nb 2\n\n#c2\n\nc 3\n#c3\n"));
    }

    [TestMethod]
    public void ReadRecords_CommentsAreData_ReadsCommentLinesAsFields()
    {
        Assert.AreEqual(
            "a=1,#c1=,b=2\n#c2=\nc=3,#c3=\n",
            ReadAsDkvp(new RecordReaderOptions(), "a 1\n#c1\nb 2\n\n#c2\n\nc 3\n#c3\n"));
    }

    [TestMethod]
    public void ReadRecords_RepeatedNames_DedupesUnlessTurnedOff()
    {
        Assert.AreEqual("a=1,a_2=2,a_3=3\n", ReadAsDkvp(new RecordReaderOptions(), "a 1\na 2\na 3\n"));
        Assert.AreEqual("a=3\n", ReadAsDkvp(new RecordReaderOptions { DedupeFieldNames = false }, "a 1\na 2\na 3\n"));
    }

    [TestMethod]
    public void ReadRecords_Ips_SplitsAtIt()
    {
        Assert.AreEqual(
            "k=1,kk=2,=v,none=,key=\n",
            ReadAsDkvp(new RecordReaderOptions { PairSeparator = ":" }, "k:1\nkk::2\n:::v\nnone\nkey:\n"));
    }

    [TestMethod]
    public void ReadRecords_LongerIps_StepsOneCharacterPastIt()
    {
        Assert.AreEqual(
            "k = 1,kk =b2,k3 a=3\n",
            ReadAsDkvp(new RecordReaderOptions { PairSeparator = "ab" }, "k ab 1\nkk abab2\nk3 aab3\n"));
    }

    [TestMethod]
    public void ReadRecords_IpsRegex_SplitsAtFirstMatch()
    {
        Assert.AreEqual(
            "k = 1,kk =ab2,k3 a=3\n",
            ReadAsDkvp(new RecordReaderOptions { PairSeparatorRegex = "ab+" }, "k ab 1\nkk abab2\nk3 aab3\n"));
        Assert.AreEqual("k=1,nomatch=\n", ReadAsDkvp(new RecordReaderOptions { PairSeparatorRegex = "-" }, "k-1\nnomatch\n"));
    }

    [TestMethod]
    public void ReadRecords_Ifs_EndsLinesAtIt()
    {
        Assert.AreEqual("a=1,b=2\nc=3\n", ReadAsDkvp(new RecordReaderOptions { FieldSeparator = ";" }, "a 1;b 2;;c 3;"));
    }

    [TestMethod]
    public void ReadRecords_EmptyIps_ReadsEachLineAsANameWithAnEmptyValue()
    {
        Assert.AreEqual("a 1=,b 2=\n", ReadAsDkvp(new RecordReaderOptions { PairSeparator = string.Empty }, "a 1\nb 2\n"));
    }

    [TestMethod]
    public void ReadRecords_EmptyIfs_Throws()
    {
        XtabRecordReader reader = new(new RecordReaderOptions { FieldSeparator = string.Empty });
        using StringReader input = new("a 1\n");

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(input, TextWriter.Null).ToList());

        Assert.AreEqual("mlr: empty IRS", error.Message);
    }

    [TestMethod]
    public void ReadRecords_NullArguments_Throw()
    {
        XtabRecordReader reader = new(new RecordReaderOptions());
        using StringReader input = new(string.Empty);

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(input, null!));
    }

    private static string ReadAsDkvp(RecordReaderOptions options, string input) =>
        RoundTrip.Run(new XtabRecordReader(options), new DkvpRecordWriter(new RecordWriterOptions()), input).Records;
}
