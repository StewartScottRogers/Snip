using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;

namespace Snip.Miller.Formats.Nidx;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --inidx --odkvp [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class NidxRecordReaderTests
{
    private const string Spread = "  a   b\tc  \n\n%% x\nd  e\n";
    private const string Edged = " p  q\tr \n\n";

    [TestMethod]
    public void ReadRecords_Defaults_SplitsAtRunsOfSpacesAndTabs()
    {
        (string records, _) = Run(Spread, new RecordReaderOptions());

        Assert.AreEqual("1=,2=a,3=b,4=c,5=\n\n1=%%,2=x\n1=d,2=e\n", records);
    }

    [TestMethod]
    public void ReadRecords_IfsSpace_SplitsAtEverySpace()
    {
        (string records, _) = Run(Edged, new RecordReaderOptions { FieldSeparator = SeparatorNames.Resolve("space") });

        Assert.AreEqual("1=,2=p,3=,4=q\tr,5=\n\n", records);
    }

    [TestMethod]
    public void ReadRecords_IfsSpaceRepifs_DropsEmptyFields()
    {
        (string records, _) = Run(Spread, new RecordReaderOptions { FieldSeparator = " ", AllowRepeatFieldSeparator = true });

        Assert.AreEqual("1=a,2=b\tc\n\n1=%%,2=x\n1=d,2=e\n", records);
    }

    [TestMethod]
    public void ReadRecords_RepifsAlone_SplitsAtRunsOfSpaces()
    {
        (string records, _) = Run(Edged, new RecordReaderOptions { AllowRepeatFieldSeparator = true });

        Assert.AreEqual("1=p,2=q\tr\n\n", records);
    }

    [TestMethod]
    [DataRow("tab", "1= p  q,2=r \n\n")]
    [DataRow("comma", "1= p  q\tr \n\n")]
    [DataRow("spaces", "1= p  q\tr \n\n")]
    public void ReadRecords_OtherIfs_SplitsAtIt(string ifs, string expected)
    {
        (string records, _) = Run(Edged, new RecordReaderOptions { FieldSeparator = SeparatorNames.Resolve(ifs) });

        Assert.AreEqual(expected, records);
    }

    [TestMethod]
    public void ReadRecords_IfsRegex_SplitsAtMatches()
    {
        (string records, _) = Run(Spread, new RecordReaderOptions { FieldSeparatorRegex = "[ \t]+" });
        (string empty, _) = Run("baaa\n", new RecordReaderOptions { FieldSeparatorRegex = "a*" });

        Assert.AreEqual("1=,2=a,3=b,4=c,5=\n\n1=%%,2=x\n1=d,2=e\n", records);
        Assert.AreEqual("1=b,2=\n", empty);
    }

    [TestMethod]
    public void ReadRecords_CommentFlags_SkipOrPassThePrefixedLines()
    {
        (string skipped, string none) = Run(Spread, new RecordReaderOptions { Comments = CommentHandling.Skip, CommentPrefix = "%%" });
        (string passed, string comments) = Run(Spread, new RecordReaderOptions { Comments = CommentHandling.Pass, CommentPrefix = "%%" });
        (string hash, string noHash) = Run(Spread, new RecordReaderOptions { Comments = CommentHandling.Pass });

        Assert.AreEqual("1=,2=a,3=b,4=c,5=\n\n1=d,2=e\n", skipped);
        Assert.AreEqual(string.Empty, none);
        Assert.AreEqual(skipped, passed);
        Assert.AreEqual("%% x\n", comments);
        Assert.AreEqual("1=,2=a,3=b,4=c,5=\n\n1=%%,2=x\n1=d,2=e\n", hash);
        Assert.AreEqual(string.Empty, noHash);
    }

    private static (string Records, string Comments) Run(string input, RecordReaderOptions options) =>
        RoundTrip.Run(new NidxRecordReader(options), new DkvpRecordWriter(new RecordWriterOptions()), input);
}
