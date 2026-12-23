using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Xtab;

/// <summary>Each expected output was measured with mlr 6.24.0 (<c>--idkvp --oxtab</c>).</summary>
[TestClass]
public sealed class XtabRecordWriterTests
{
    private const string Records = "a=1,bbb=hello,cc=\n\nx=3\nlongername=-2.50,y=0xff\n";

    private const string WideRecords = "a=1,b=日本語\nlonger=x,y=\n";

    [TestMethod]
    public void WriteRecord_Defaults_PadsNamesAndPartsRecordsWithBlankLines()
    {
        Assert.AreEqual(
            "a   1\nbbb hello\ncc  \n\n\nx 3\n\nlongername -2.50\ny          0xff\n",
            WriteAsXtab(new RecordWriterOptions(), new XtabWriterOptions(), Records));
    }

    [TestMethod]
    public void WriteRecord_RightAlignValues_PadsValuesOnTheLeft()
    {
        Assert.AreEqual(
            "a       1\nbbb hello\ncc       \n\n\nx 3\n\nlongername -2.50\ny           0xff\n",
            WriteAsXtab(new RecordWriterOptions(), new XtabWriterOptions { RightAlignValues = true }, Records));
    }

    [TestMethod]
    public void WriteRecord_OneCharacterOps_PadsWithIt()
    {
        Assert.AreEqual(
            "a:::1\nbbb:hello\ncc::\n\n\nx:3\n\nlongername:-2.50\ny::::::::::0xff\n",
            WriteAsXtab(new RecordWriterOptions { PairSeparator = ":" }, new XtabWriterOptions(), Records));
        Assert.AreEqual(
            "a→→→1\nbbb→hello\ncc→→\n\n\nx→3\n\nlongername→-2.50\ny→→→→→→→→→→0xff\n",
            WriteAsXtab(new RecordWriterOptions { PairSeparator = "→" }, new XtabWriterOptions(), Records));
    }

    [TestMethod]
    public void WriteRecord_LongerOps_WritesItOnceUnpadded()
    {
        Assert.AreEqual(
            "aab1\nbbbabhello\nccab\n\n\nxab3\n\nlongernameab-2.50\nyab0xff\n",
            WriteAsXtab(new RecordWriterOptions { PairSeparator = "ab" }, new XtabWriterOptions(), Records));
    }

    [TestMethod]
    public void WriteRecord_Ofs_EndsEachLineWithIt()
    {
        Assert.AreEqual(
            "a   1;bbb hello;cc  ;;;x 3;;longername -2.50;y          0xff;",
            WriteAsXtab(new RecordWriterOptions { FieldSeparator = ";" }, new XtabWriterOptions(), Records));
    }

    [TestMethod]
    public void WriteRecord_Ors_IsNotUsed()
    {
        Assert.AreEqual(
            "a   1\nbbb hello\ncc  \n\n\nx 3\n\nlongername -2.50\ny          0xff\n",
            WriteAsXtab(new RecordWriterOptions { RecordSeparator = ";" }, new XtabWriterOptions(), Records));
    }

    [TestMethod]
    public void WriteRecord_WideCharacters_PadsByDisplayWidth()
    {
        Assert.AreEqual(
            "a     1\nhéllo 2\n日本  3\n",
            WriteAsXtab(new RecordWriterOptions(), new XtabWriterOptions(), "a=1,héllo=2,日本=3\n"));
        Assert.AreEqual(
            "a      1\nb 日本語\n\nlonger x\ny       \n",
            WriteAsXtab(new RecordWriterOptions(), new XtabWriterOptions { RightAlignValues = true }, WideRecords));
        Assert.AreEqual(
            "aab     1\nbab日本語\n\nlongerabx\nyab \n",
            WriteAsXtab(new RecordWriterOptions { PairSeparator = "ab" }, new XtabWriterOptions { RightAlignValues = true }, WideRecords));
    }

    [TestMethod]
    public void WriteRecord_XtabInput_RoundTrips()
    {
        (string records, _) = RoundTrip.Run(
            new XtabRecordReader(new RecordReaderOptions()),
            new XtabRecordWriter(new RecordWriterOptions(), new XtabWriterOptions()),
            "x 1\nyy  2\nzzz\n\n\n\nabc 3.5\n   lead\n");

        Assert.AreEqual("x   1\nyy  2\nzzz \n\nabc 3.5\n    lead\n", records);
    }

    [TestMethod]
    public void WriteRecord_NullArguments_Throw()
    {
        XtabRecordWriter writer = new(new RecordWriterOptions(), new XtabWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new XtabRecordWriter(new RecordWriterOptions(), null!));
    }

    private static string WriteAsXtab(RecordWriterOptions options, XtabWriterOptions xtabOptions, string dkvp) =>
        RoundTrip.Run(new DkvpRecordReader(new RecordReaderOptions()), new XtabRecordWriter(options, xtabOptions), dkvp).Records;

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_WritesMultiLineJson() =>
        Assert.AreEqual(
            "a 1\nm {\n  \"p|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n}\nr [1, \"b,c\"]\ne {}\nf []\n",
            CollectionFields.Write(new XtabRecordWriter(new RecordWriterOptions(), new XtabWriterOptions())));

    [TestMethod]
    public void WriteRecord_MapAndArrayFieldsRightAligned_PadsByTheWholeJsonsWidth() =>
        Assert.AreEqual(
            "a                                                       1\nm {\n  \"p|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n}\nr                                              [1, \"b,c\"]\ne                                                      {}\nf                                                      []\n",
            CollectionFields.Write(new XtabRecordWriter(new RecordWriterOptions(), new XtabWriterOptions { RightAlignValues = true })));
}
