using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Pprint;

namespace Snip.Miller.Formats.Box;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ibox --odkvp [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class BoxRecordReaderTests
{
    private const string Blocks = "┌──┐\n│ a │ b │\n├──┤\n│ 1 │ x\\│y │\n#cm\n│ - │  │\n\n│ c │\nno bars\n│ 5 │\n└──┘\n";
    private const string Ragged = "│ a │ b │\n│ 1 │\n│ 1 │ 2 │ 3 │\n";

    [TestMethod]
    public void ReadRecords_PassComments_ReadsBlocksAndUnescapesBars()
    {
        (string records, string comments) = Run(Blocks, new RecordReaderOptions { Comments = CommentHandling.Pass }, new TableReaderOptions());

        Assert.AreEqual("a=1,b=x│y\na=-,b=\nc=5\n", records);
        Assert.AreEqual("#cm\n", comments);
    }

    [TestMethod]
    public void ReadRecords_FieldSeparator_IsNotUsed()
    {
        (string records, _) = Run(
            Blocks,
            new RecordReaderOptions { FieldSeparator = ";", AllowRepeatFieldSeparator = true, Comments = CommentHandling.Skip },
            new TableReaderOptions());

        Assert.AreEqual("a=1,b=x│y\na=-,b=\nc=5\n", records);
    }

    [TestMethod]
    public void ReadRecords_LengthMismatch_ThrowsNamingBox()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => Run(Ragged, new RecordReaderOptions(), new TableReaderOptions { FileName = "b2.box" }));

        Assert.AreEqual("mlr: box header/data length mismatch 2 != 1 at filename b2.box line 2", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_AllowRagged_FillsMissingAndNamesExtraByPosition()
    {
        (string records, _) = Run(Ragged, new RecordReaderOptions(), new TableReaderOptions { AllowRaggedInput = true });

        Assert.AreEqual("a=1,b=\na=1,b=2,3=3\n", records);
    }

    [TestMethod]
    public void ReadRecords_ByteOrderMarkAndRepeatedName_ReadsTheRowAndDedupes()
    {
        (string records, _) = Run("\uFEFF│ a │ a │\n│ 1 │ 2 │\n", new RecordReaderOptions(), new TableReaderOptions());

        Assert.AreEqual("a=1,a_2=2\n", records);
    }

    [TestMethod]
    public void ReadRecords_BoxOutputReadBack_GivesTheRecords()
    {
        string box = RoundTrip.Run(
            new DkvpRecordReader(new RecordReaderOptions()),
            new BoxRecordWriter(new RecordWriterOptions(), new PprintWriterOptions()),
            "a=1,bbb=,c=x│y\na=pan,bbb=0xff,c=\nz=3,名=日本\n").Records;

        (string records, _) = Run(box, new RecordReaderOptions(), new TableReaderOptions());

        Assert.AreEqual("a=1,bbb=,c=x│y\na=pan,bbb=0xff,c=\nz=3,名=日本\n", records);
    }

    private static (string Records, string Comments) Run(string input, RecordReaderOptions options, TableReaderOptions table) =>
        RoundTrip.Run(new BoxRecordReader(options, table), new DkvpRecordWriter(new RecordWriterOptions()), input);
}
