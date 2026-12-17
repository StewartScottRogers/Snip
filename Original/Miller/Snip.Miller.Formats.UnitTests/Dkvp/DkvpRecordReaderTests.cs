using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvp;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --idkvp --odkvp [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class DkvpRecordReaderTests
{
    private const string Mixed = "a=1,b=2,c=3\nx=4,y\n\n#c1\nz=,=5,w=x=y\r\nlast=9";

    [TestMethod]
    public void ReadRecords_Defaults_ReadsAsMillerDoes()
    {
        (string records, string comments) = Run(Mixed, new RecordReaderOptions());

        Assert.AreEqual("a=1,b=2,c=3\nx=4,2=y\n\n1=#c1\nz=,=5,w=x=y\nlast=9\n", records);
        Assert.AreEqual(string.Empty, comments);
    }

    [TestMethod]
    public void ReadRecords_PassComments_SendsCommentLinesToCommentOutput()
    {
        (string records, string comments) = Run(Mixed, new RecordReaderOptions { Comments = CommentHandling.Pass });

        Assert.AreEqual("a=1,b=2,c=3\nx=4,2=y\n\nz=,=5,w=x=y\nlast=9\n", records);
        Assert.AreEqual("#c1\n", comments);
    }

    [TestMethod]
    public void ReadRecords_SkipComments_DropsCommentLines()
    {
        (string records, string comments) = Run(Mixed, new RecordReaderOptions { Comments = CommentHandling.Skip });

        Assert.AreEqual("a=1,b=2,c=3\nx=4,2=y\n\nz=,=5,w=x=y\nlast=9\n", records);
        Assert.AreEqual(string.Empty, comments);
    }

    [TestMethod]
    public void ReadRecords_PassCommentsCrLf_DropsCarriageReturnAndEndsInLineFeed()
    {
        (string records, string comments) = Run("a=1,a=2,b\r\n#c\r\n", new RecordReaderOptions { Comments = CommentHandling.Pass });

        Assert.AreEqual("a=1,a_2=2,3=b\n", records);
        Assert.AreEqual("#c\n", comments);
    }

    [TestMethod]
    public void ReadRecords_CommentsWithPrefix_MatchOnlyAtLineStart()
    {
        const string Input = "a=1,,b=2;;c=3\n// cmt\nx:=5,,y=6 # not\n";

        (string skipped, _) = Run(Input, new RecordReaderOptions { Comments = CommentHandling.Skip, CommentPrefix = "//" });
        (string passed, string comments) = Run(Input, new RecordReaderOptions { Comments = CommentHandling.Pass, CommentPrefix = "//" });
        (string hash, _) = Run(Input, new RecordReaderOptions { Comments = CommentHandling.Pass });

        Assert.AreEqual("a=1,b=2;;c=3\nx:=5,y=6 # not\n", skipped);
        Assert.AreEqual(skipped, passed);
        Assert.AreEqual("// cmt\n", comments);
        Assert.AreEqual("a=1,b=2;;c=3\n1=// cmt\nx:=5,y=6 # not\n", hash);
    }

    [TestMethod]
    public void ReadRecords_RepeatedNames_DedupesWithSuffixes()
    {
        (string records, _) = Run("a=1,a=2,a_2=3,a=4\n", new RecordReaderOptions());

        Assert.AreEqual("a=1,a_2=2,a_2_2=3,a_3=4\n", records);
    }

    [TestMethod]
    public void ReadRecords_NoDedupeFieldNames_OverwritesInPlace()
    {
        (string records, _) = Run("a=1,a=2,a_2=3,a=4\n", new RecordReaderOptions { DedupeFieldNames = false });

        Assert.AreEqual("a=4,a_2=3\n", records);
    }

    [TestMethod]
    public void ReadRecords_EmptyFields_SkipsThemButCountsTheirPositions()
    {
        (string records, _) = Run("x,,y,=\n", new RecordReaderOptions());

        Assert.AreEqual("1=x,3=y,=\n", records);
    }

    [TestMethod]
    public void ReadRecords_Repifs_CollapsesRunsOfTheSeparator()
    {
        (string positions, _) = Run("x,,y\n", new RecordReaderOptions { AllowRepeatFieldSeparator = true });
        (string pairs, _) = Run("a=1,,b=2;;c=3\n", new RecordReaderOptions { AllowRepeatFieldSeparator = true });

        Assert.AreEqual("1=x,2=y\n", positions);
        Assert.AreEqual("a=1,b=2;;c=3\n", pairs);
    }

    [TestMethod]
    public void ReadRecords_MultiCharacterIfs_SplitsAtIt()
    {
        (string records, _) = Run("a=1,,b=2;;c=3\n", new RecordReaderOptions { FieldSeparator = ";;" });

        Assert.AreEqual("a=1,,b=2,c=3\n", records);
    }

    [TestMethod]
    public void ReadRecords_IfsRegexAndIpsRegex_SplitAtMatches()
    {
        RecordReaderOptions options = new() { FieldSeparatorRegex = "[,;]+", PairSeparatorRegex = ":?=" };

        (string records, _) = Run("a=1,,b=2;;c=3\n// cmt\nx:=5,,y=6 # not\n", options);

        Assert.AreEqual("a=1,b=2,c=3\n1=// cmt\nx=5,y=6 # not\n", records);
    }

    [TestMethod]
    public void ReadRecords_RegexAlongsideLiteral_RegexWins()
    {
        RecordReaderOptions options = new() { FieldSeparator = ",", FieldSeparatorRegex = "[;]", PairSeparator = ":", PairSeparatorRegex = "=" };

        (string records, _) = Run("a=1;b=2\r\n", options);

        Assert.AreEqual("a=1,b=2\n", records);
    }

    [TestMethod]
    public void ReadRecords_IfsSpacesAsLiteral_DoesNotSplit()
    {
        (string literal, _) = Run("a=1  b=2\n", new RecordReaderOptions { FieldSeparator = SeparatorNames.Resolve("spaces") });
        (string regex, _) = Run("a=1  b=2\n", new RecordReaderOptions { FieldSeparatorRegex = SeparatorNames.ResolveRegex("spaces") });

        Assert.AreEqual("a=1  b=2\n", literal);
        Assert.AreEqual("a=1,b=2\n", regex);
    }

    [TestMethod]
    public void ReadRecords_IfsRegexSemicolonName_IsLiteralPattern()
    {
        (string records, _) = Run("a=1;b=2\n", new RecordReaderOptions { FieldSeparatorRegex = SeparatorNames.ResolveRegex("semicolon") });

        Assert.AreEqual("a=1;b=2\n", records);
    }

    [TestMethod]
    public void ReadRecords_EmptyMatchingRegexes_SplitAsGoDoes()
    {
        (string fields, _) = Run("a=1\n", new RecordReaderOptions { FieldSeparatorRegex = "x*" });
        (string pairs, _) = Run("a=1\n", new RecordReaderOptions { PairSeparatorRegex = "x*" });

        Assert.AreEqual("1=a,=,3=1\n", fields);
        Assert.AreEqual("a==1\n", pairs);
    }

    [TestMethod]
    public void ReadRecords_EmptyIfsAndIps_SplitBetweenCharacters()
    {
        (string fields, _) = Run("ab=1\n", new RecordReaderOptions { FieldSeparator = string.Empty });
        (string pairs, _) = Run("ab=1,c\n", new RecordReaderOptions { PairSeparator = string.Empty });

        Assert.AreEqual("1=a,2=b,=,4=1\n", fields);
        Assert.AreEqual("a=b=1,2=c\n", pairs);
    }

    [TestMethod]
    [DataRow("a=1;b=2\r\n", ";", "a=1\nb=2\r\n\n")]
    [DataRow("a=1;;b=2;", "semicolon", "a=1\n\nb=2\n")]
    [DataRow("a=1\rb=2\r", "lf", "a=1\rb=2\r\n")]
    [DataRow("a=1\rb=2\r", "cr", "a=1\nb=2\n")]
    [DataRow("a=1\nb=2\r\nc=3", "crlf", "a=1\nb=2\nc=3\n")]
    public void ReadRecords_Irs_SplitsRecordsAtIt(string input, string irs, string expected)
    {
        (string records, _) = Run(input, new RecordReaderOptions { RecordSeparator = SeparatorNames.Resolve(irs) });

        Assert.AreEqual(expected, records);
    }

    [TestMethod]
    public void ReadRecords_EmptyIrs_ThrowsMillerMessage()
    {
        DkvpRecordReader reader = new(new RecordReaderOptions { RecordSeparator = string.Empty });
        using StringReader input = new("a=1\n");

        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(input, TextWriter.Null));

        Assert.AreEqual("mlr: empty IRS", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_BadIfsRegex_ThrowsMillerMessage()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => new DkvpRecordReader(new RecordReaderOptions { FieldSeparatorRegex = "(" }));

        Assert.AreEqual("mlr: error parsing regexp: missing closing ): `(`", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_ByteOrderMark_StaysInTheFirstName()
    {
        (string records, _) = Run("\uFEFFa=1\n", new RecordReaderOptions());

        Assert.AreEqual("\uFEFFa=1\n", records);
    }

    [TestMethod]
    public void ReadRecords_Values_InferTypesAndKeepTheirText()
    {
        DkvpRecordReader reader = new(new RecordReaderOptions());
        using StringReader input = new("a=0x1F,c=1.50,d=-,e=abc\n");

        MillerMap record = reader.ReadRecords(input, TextWriter.Null).Single();

        Assert.AreEqual(31L, record.Get("a").IntValue);
        Assert.AreEqual("1.50", record.Get("c").OutputText);
        Assert.AreEqual(MillerValueKind.String, record.Get("d").Kind);
        Assert.AreEqual(MillerValueKind.String, record.Get("e").Kind);
    }

    private static (string Records, string Comments) Run(string input, RecordReaderOptions options) =>
        RoundTrip.Run(new DkvpRecordReader(options), new DkvpRecordWriter(new RecordWriterOptions()), input);
}
