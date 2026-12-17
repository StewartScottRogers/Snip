using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;

namespace Snip.Miller.Formats.Pprint;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ipprint --odkvp [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class PprintRecordReaderTests
{
    private const string Blocks = "\uFEFFa   bbb   c\n1   -     x\n\n#cm\nx y\n3 4\r\n  5    6  \n";
    private const string Barred = "+---+-----+\n| a | b   |\n+---+-----+\n| 1 |     |\n| - | 2 |\n+---+-----+\n\n| x |\n| 5 |\n";
    private const string Ragged = "a b c\n1 2\n3 4 5 6\n";

    [TestMethod]
    public void ReadRecords_PassComments_ReadsBlocksWithDashAsEmpty()
    {
        (string records, string comments) = Run(Blocks, new RecordReaderOptions { Comments = CommentHandling.Pass }, new TableReaderOptions());

        Assert.AreEqual("a=1,bbb=,c=x\nx=3,y=4\nx=5,y=6\n", records);
        Assert.AreEqual("#cm\n", comments);
    }

    [TestMethod]
    public void ReadRecords_SkipComments_DropsTheComment()
    {
        (string records, string comments) = Run(Blocks, new RecordReaderOptions { Comments = CommentHandling.Skip }, new TableReaderOptions());

        Assert.AreEqual("a=1,bbb=,c=x\nx=3,y=4\nx=5,y=6\n", records);
        Assert.AreEqual(string.Empty, comments);
    }

    [TestMethod]
    public void ReadRecords_CommentAsData_IsTheNextHeaderAndMismatches()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => Run(Blocks, new RecordReaderOptions(), new TableReaderOptions { FileName = "p2.txt" }));

        Assert.AreEqual("mlr: CSV header/data length mismatch 1 != 2 at filename p2.txt line 5", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeader_NamesFieldsByPosition()
    {
        (string records, _) = Run("a b\n1 -\n\nx y z\n", new RecordReaderOptions(), new TableReaderOptions { ImplicitHeader = true });

        Assert.AreEqual("1=a,2=b\n1=1,2=\n1=x,2=y,3=z\n", records);
    }

    [TestMethod]
    public void ReadRecords_AllowRagged_FillsMissingAndNamesExtraByPosition()
    {
        (string records, _) = Run(Ragged, new RecordReaderOptions(), new TableReaderOptions { AllowRaggedInput = true });

        Assert.AreEqual("a=1,b=2,c=\na=3,b=4,c=5,4=6\n", records);
    }

    [TestMethod]
    public void ReadRecords_RaggedWithoutOption_ThrowsNamingStdin()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => Run(Ragged, new RecordReaderOptions(), new TableReaderOptions()));

        Assert.AreEqual("mlr: CSV header/data length mismatch 3 != 2 at filename (stdin) line 2", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_IfsComma_StillDropsEmptyFields()
    {
        (string records, _) = Run("a,b\n1,,-\n", new RecordReaderOptions { FieldSeparator = "," }, new TableReaderOptions());

        Assert.AreEqual("a=1,b=\n", records);
    }

    [TestMethod]
    public void ReadRecords_BarredInput_ReadsCellsBetweenBars()
    {
        (string records, _) = Run(Barred, new RecordReaderOptions(), new TableReaderOptions(), barredInput: true);

        Assert.AreEqual("a=1,b=\na=-,b=2\nx=5\n", records);
    }

    [TestMethod]
    public void ReadRecords_BarredInputImplicitHeader_ReadsHeaderAsData()
    {
        (string records, _) = Run(Barred, new RecordReaderOptions(), new TableReaderOptions { ImplicitHeader = true }, barredInput: true);

        Assert.AreEqual("1=a,2=b\n1=1,2=\n1=-,2=2\n1=x\n1=5\n", records);
    }

    [TestMethod]
    public void ReadRecords_BarredInputBarInValue_Throws()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => Run(
            "+---+-----+\n| a | b   |\n+---+-----+\n| 1 | p|q |\n+---+-----+\n",
            new RecordReaderOptions(),
            new TableReaderOptions { FileName = "b2.txt" },
            barredInput: true));

        Assert.AreEqual("mlr: PPRINT-barred header/data length mismatch 2 != 3 at filename b2.txt line 4", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_PprintOutputReadBack_GivesTheRecords()
    {
        (string records, _) = Run("a bbb   c\n1 hello -\n\nx     y\n3     4\n55555 -\n", new RecordReaderOptions(), new TableReaderOptions());

        Assert.AreEqual("a=1,bbb=hello,c=\nx=3,y=4\nx=55555,y=\n", records);
    }

    [TestMethod]
    public void Constructor_NullTable_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new PprintRecordReader(new RecordReaderOptions(), null!, barredInput: false));

    [TestMethod]
    public void ReadRecords_NullInput_Throws()
    {
        PprintRecordReader reader = new(new RecordReaderOptions(), new TableReaderOptions(), barredInput: false);

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(null!, TextWriter.Null));
    }

    [TestMethod]
    public void ReadRecords_NullCommentOutput_Throws()
    {
        PprintRecordReader reader = new(new RecordReaderOptions(), new TableReaderOptions(), barredInput: false);

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(TextReader.Null, null!));
    }

    private static (string Records, string Comments) Run(string input, RecordReaderOptions options, TableReaderOptions table, bool barredInput = false) =>
        RoundTrip.Run(new PprintRecordReader(options, table, barredInput), new DkvpRecordWriter(new RecordWriterOptions()), input);
}
