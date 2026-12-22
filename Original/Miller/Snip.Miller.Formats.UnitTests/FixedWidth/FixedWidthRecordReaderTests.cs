using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Pprint;

namespace Snip.Miller.Formats.FixedWidth;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ipprint --odkvp --ofs ';' --fixed [specification] [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class FixedWidthRecordReaderTests
{
    /// <summary>What <c>--fw</c> means.</summary>
    private const string Fw = "left-align-multi-word";

    private const string Blocks = "Seq No  Name     Qty\n------  ----     ---\n1       pan cake 0x1\n22      -\n\nx   y\n===\n3   4 5\n";
    private const string RightAligned = "  x  long name    n\n 12     pan go   3\n  7        eks  114\n";
    private const string Small = "a   bb\n1   2\n";
    private const string Untidy = "#c x\n a   a\n1    2\r\n-  =\n─── ─\n-    3\n   \nq\n";

    private static readonly TableReaderOptions Ragged = new() { AllowRaggedInput = true };

    [TestMethod]
    [DataRow("left-align", "Seq=1;No=;Name=pan cake;Qty=0x1\nSeq=22;No=;Name=-;Qty=\nx=3;y=4 5\n")]
    [DataRow("left-align-multi-word", "Seq No=1;Name=pan cake;Qty=0x1\nSeq No=22;Name=-;Qty=\nx=3;y=4 5\n")]
    [DataRow("right-align", "Seq=1;No=;Name=pan;Qty=cake 0x1\nSeq=22;No=;Name=-;Qty=\nx=3;y=4 5\n")]
    [DataRow("right-align-multi-word", "Seq No=1;Name=pan;Qty=cake 0x1\nSeq No=22;Name=-;Qty=\nx=3;y=4 5\n")]
    [DataRow("widths:8,9", "Seq No=1;Name=pan cake;Qty=0x1\nSeq No=22;Name=-;Qty=\nx   y=3   4 5\n")]
    [DataRow("widths: 8 , +9", "Seq No=1;Name=pan cake;Qty=0x1\nSeq No=22;Name=-;Qty=\nx   y=3   4 5\n")]
    [DataRow("widths:8,9,3", "Seq No=1;Name=pan cake;Qty=0x1\nSeq No=22;Name=-;Qty=\nx   y=3   4 5\n")]
    [DataRow("widths:", "Seq No  Name     Qty=1       pan cake 0x1\nSeq No  Name     Qty=22      -\nx   y=3   4 5\n")]
    public void ReadRecords_EachSpecificationOnLeftAlignedText_SplitsAsMiller(string specification, string expected) =>
        Assert.AreEqual(expected, Run(Blocks, specification, Ragged));

    [TestMethod]
    [DataRow("left-align", "=1;x=2;long=pa;name=n go   3;n=\n=;x=7;long=;name=eks  11;n=4\n")]
    [DataRow("left-align-multi-word", "=1;x=2;long name=pan go   3;n=\n=;x=7;long name=eks  11;n=4\n")]
    [DataRow("right-align", "x=12;long=p;name=an go;n=3\nx=7;long=;name=eks;n=114\n")]
    [DataRow("right-align-multi-word", "x=12;long name=pan go;n=3\nx=7;long name=eks;n=114\n")]
    public void ReadRecords_EachAlignmentOnRightAlignedText_SplitsAsMiller(string specification, string expected) =>
        Assert.AreEqual(expected, Run(RightAligned, specification, Ragged));

    [TestMethod]
    [DataRow("left-align-multi-word", "Order No=1     2;Name Qty=3    4\n")]
    [DataRow("right-align-multi-word", "Order No Name Qty=1     2  3    4\n")]
    public void ReadRecords_MultiWordOverSingleSpaces_PartsOnlyLeftAlignedAtEverySecond(string specification, string expected) =>
        Assert.AreEqual(expected, Run("Order No Name Qty\n1     2  3    4\n", specification, Ragged));

    [TestMethod]
    public void ReadRecords_ShortLineWithoutRagged_Throws()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => Run(Blocks, Fw, new TableReaderOptions { FileName = "f1.txt" }));

        Assert.AreEqual("mlr: fixed-width header/data length mismatch 3 != 2 at filename f1.txt line 4", exception.Message);
    }

    [TestMethod]
    [DataRow("widths:0", "mlr: not a positive width: 0")]
    [DataRow("widths:-1", "mlr: not a positive width: -1")]
    [DataRow("widths:x", "mlr: invalid width: x, error: strconv.Atoi: parsing \"x\": invalid syntax")]
    [DataRow("widths: x\"y", "mlr: invalid width:  x\"y, error: strconv.Atoi: parsing \"x\\\"y\": invalid syntax")]
    [DataRow("widths:4,", "mlr: invalid width: , error: strconv.Atoi: parsing \"\": invalid syntax")]
    [DataRow("widths:1_0", "mlr: invalid width: 1_0, error: strconv.Atoi: parsing \"1_0\": invalid syntax")]
    [DataRow("widths:99999999999999999999", "mlr: invalid width: 99999999999999999999, error: strconv.Atoi: parsing \"99999999999999999999\": value out of range")]
    [DataRow("bogusspec", "mlr: unknown spec: bogusspec")]
    [DataRow("widthsss", "mlr: unknown spec: widthsss")]
    public void ReadRecords_BadSpecification_ThrowsMillersError(string specification, string expected)
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => Run(Small, specification, new TableReaderOptions()));

        Assert.AreEqual(expected, exception.Message);
    }

    /// <summary>mlr 6.24.0 panics on a specification under seven characters; Snip gives the error the longer ones get (ADR-0189).</summary>
    [TestMethod]
    public void ReadRecords_SpecificationTooShortForMiller_ThrowsUnknownSpec()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => Run(Small, "left", new TableReaderOptions()));

        Assert.AreEqual("mlr: unknown spec: left", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_WidthPastAnyLine_IsOneColumn() =>
        Assert.AreEqual("a   bb=1   2\n", Run(Small, "widths:9223372036854775807,5", new TableReaderOptions()));

    [TestMethod]
    public void ReadRecords_Untidy_SkipsRulesAndBlankLinesAndPassesComments()
    {
        (string records, string comments) = RoundTrip.Run(
            new FixedWidthRecordReader(new RecordReaderOptions { Comments = CommentHandling.Pass }, Ragged, new FixedWidthColumns(Fw), barredInput: false),
            new DkvpRecordWriter(new RecordWriterOptions()),
            Untidy);

        Assert.AreEqual("a=1,a_2=2\na=-,a_2=3\na=q,a_2=\n", records);
        Assert.AreEqual("#c x\n", comments);
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeader_NamesFieldsByPosition() =>
        Assert.AreEqual("1=a;2=bb\n1=1;2=2\n", Run(Small, Fw, new TableReaderOptions { ImplicitHeader = true }));

    [TestMethod]
    public void ReadRecords_AccentedText_CountsBytes()
    {
        Assert.AreEqual("nom=été;ville=Paris\nnom=abc;ville=Évry\n", Run("nom  ville\nété  Paris\nabc  Évry\n", Fw, new TableReaderOptions()));
        Assert.AreEqual("été=abc;ville=Paris\n", Run("été  ville\nabc    Paris\n", Fw, new TableReaderOptions()));
    }

    [TestMethod]
    public void ReadRecords_ByteOrderMark_ShiftsTheColumnsByItsThreeBytes()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => Run("\uFEFFa   bb\n1   2\n", Fw, new TableReaderOptions { FileName = "bom.txt" }));

        Assert.AreEqual("mlr: fixed-width header/data length mismatch 2 != 1 at filename bom.txt line 2", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_SecondInput_KeepsTheFirstInputsColumnsUntilAnEmptyLine()
    {
        FixedWidthColumns columns = new(Fw);

        Assert.AreEqual("a=1;bb=2\n", Run(Small, columns, new TableReaderOptions()));
        Assert.AreEqual("cccc=3;cc  d=4\n", Run("cccccc  d\n3       4\n", columns, new TableReaderOptions()));
        Assert.AreEqual(string.Empty, Run("\n", columns, new TableReaderOptions()));
        Assert.AreEqual("cccccc=3;d=4\n", Run("cccccc  d\n3       4\n", columns, new TableReaderOptions()));
    }

    [TestMethod]
    public void Constructor_BarredInput_ThrowsMillersError()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => new FixedWidthRecordReader(new RecordReaderOptions(), new TableReaderOptions(), new FixedWidthColumns(Fw), barredInput: true));

        Assert.AreEqual("mlr: --fixed or --fw not allowed with barred input", exception.Message);
    }

    [TestMethod]
    public void Constructor_NullColumns_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new FixedWidthRecordReader(new RecordReaderOptions(), new TableReaderOptions(), null!, barredInput: false));

    private static string Run(string input, string specification, TableReaderOptions table) => Run(input, new FixedWidthColumns(specification), table);

    private static string Run(string input, FixedWidthColumns columns, TableReaderOptions table) =>
        RoundTrip.Run(
            new FixedWidthRecordReader(new RecordReaderOptions(), table, columns, barredInput: false),
            new DkvpRecordWriter(new RecordWriterOptions { FieldSeparator = ";" }),
            input).Records;
}
