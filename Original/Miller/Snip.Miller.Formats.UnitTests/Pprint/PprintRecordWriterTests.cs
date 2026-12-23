using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Pprint;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --idkvp --opprint [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class PprintRecordWriterTests
{
    private const string Blocks = "a=1,bbb=hello,c=\nx=3,y=4\nx=55555,y=\na=,bbb=z,c=w\n";
    private const string Numbers = "n=1,s=a,f=2.5\nn=-10,s=bb|c,f=x\nn=300,s=,f=0x1F\n";
    private const string Wide = "a=1|x,b=,c=3.5\na=-2,b=zz,c=é中\n";

    [TestMethod]
    public void WriteRecord_Plain_PadsColumnsAndShowsEmptyAsDash() =>
        Assert.AreEqual("a bbb   c\n1 hello -\n\nx     y\n3     4\n55555 -\n\na bbb c\n- z   w\n", Run(Blocks, new PprintWriterOptions()));

    [TestMethod]
    public void WriteRecord_Barred_DrawsABorderAroundEachBlock() =>
        Assert.AreEqual(
            "+---+-------+---+\n| a | bbb   | c |\n+---+-------+---+\n| 1 | hello |   |\n+---+-------+---+\n\n"
            + "+-------+---+\n| x     | y |\n+-------+---+\n| 3     | 4 |\n| 55555 |   |\n+-------+---+\n\n"
            + "+---+-----+---+\n| a | bbb | c |\n+---+-----+---+\n|   | z   | w |\n+---+-----+---+\n",
            Run(Blocks, new PprintWriterOptions { Barred = true }));

    [TestMethod]
    public void WriteRecord_Right_RightAlignsEveryColumn() =>
        Assert.AreEqual("  n    s    f\n  1    a  2.5\n-10 bb|c    x\n300    - 0x1F\n", Run(Numbers, new PprintWriterOptions { RightAlignAll = true }));

    [TestMethod]
    public void WriteRecord_BarredRight_RightAlignsInsideTheBorder() =>
        Assert.AreEqual(
            "+-----+------+------+\n|   n |    s |    f |\n+-----+------+------+\n|   1 |    a |  2.5 |\n| -10 | bb|c |    x |\n| 300 |      | 0x1F |\n+-----+------+------+\n",
            Run(Numbers, new PprintWriterOptions { Barred = true, RightAlignAll = true }));

    [TestMethod]
    public void WriteRecord_RightAlignNumeric_RightAlignsNumbersAndAllNumericHeaders() =>
        Assert.AreEqual("  n s    f\n  1 a     2.5\n-10 bb|c x\n300 -    0x1F\n", Run(Numbers, new PprintWriterOptions { RightAlignNumeric = true }));

    [TestMethod]
    public void WriteRecord_WideCharacters_CountTwoColumns() =>
        Assert.AreEqual("a   b  c\n1|x -  3.5\n-2  zz é中\n", Run(Wide, new PprintWriterOptions()));

    [TestMethod]
    public void WriteRecord_BarredRightAlignNumeric_LeavesEmptyCellsBlank() =>
        Assert.AreEqual(
            "+-----+----+-----+\n| a   | b  | c   |\n+-----+----+-----+\n| 1|x |    | 3.5 |\n|  -2 | zz | é中 |\n+-----+----+-----+\n",
            Run(Wide, new PprintWriterOptions { Barred = true, RightAlignNumeric = true }));

    [TestMethod]
    public void WriteRecord_BarredUnicodeRight_DrawsBoxCharacters() =>
        Assert.AreEqual(
            "┌─────┬────┬─────┐\n│   a │  b │   c │\n├─────┼────┼─────┤\n│ 1|x │    │ 3.5 │\n│  -2 │ zz │ é中 │\n└─────┴────┴─────┘\n",
            Run(Wide, new PprintWriterOptions { BarredUnicode = true, RightAlignAll = true }));

    [TestMethod]
    public void WriteRecord_Headerless_LeavesOutHeaders() =>
        Assert.AreEqual("1 hello -\n\n3     4\n55555 -\n\n- z   w\n", Run(Blocks, new PprintWriterOptions { HeaderlessOutput = true }));

    [TestMethod]
    public void WriteRecord_OfsTab_SeparatesWithTabs()
    {
        (string records, _) = RoundTrip.Run(
            new DkvpRecordReader(new RecordReaderOptions()),
            new PprintRecordWriter(new RecordWriterOptions { FieldSeparator = "\t" }, new PprintWriterOptions()),
            Blocks);

        Assert.AreEqual("a\tbbb  \tc\n1\thello\t-\n\nx    \ty\n3    \t4\n55555\t-\n\na\tbbb\tc\n-\tz  \tw\n", records);
    }

    [TestMethod]
    public void WriteRecord_EmptyRecordBlocks_WriteNothing()
    {
        PprintRecordWriter writer = new(new RecordWriterOptions(), new PprintWriterOptions());
        using StringWriter output = new();
        MillerMap a = new();
        a.Put("a", MillerValue.FromInt(1));

        writer.WriteRecord(new MillerMap(), output);
        writer.WriteRecord(a, output);
        writer.WriteRecord(new MillerMap(), output);
        writer.EndOfStream(output);
        writer.EndOfStream(output);

        Assert.AreEqual("a\n1\n\n", output.ToString());
    }

    [TestMethod]
    public void Constructor_NullPprintOptions_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new PprintRecordWriter(new RecordWriterOptions(), null!));

    [TestMethod]
    public void WriteRecord_NullRecord_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new PprintRecordWriter(new RecordWriterOptions(), new PprintWriterOptions()).WriteRecord(null!, TextWriter.Null));

    [TestMethod]
    public void WriteRecord_NullOutput_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new PprintRecordWriter(new RecordWriterOptions(), new PprintWriterOptions()).WriteRecord(new MillerMap(), null!));

    [TestMethod]
    public void EndOfStream_NullOutput_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new PprintRecordWriter(new RecordWriterOptions(), new PprintWriterOptions()).EndOfStream(null!));

    private static string Run(string input, PprintWriterOptions options) =>
        RoundTrip.Run(new DkvpRecordReader(new RecordReaderOptions()), new PprintRecordWriter(new RecordWriterOptions(), options), input).Records;

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_WritesMultiLineJson() =>
        Assert.AreEqual(
            "a m                                                       r          e  f\n1 {\n  \"p|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n} [1, \"b,c\"] {} []\n",
            CollectionFields.Write(new PprintRecordWriter(new RecordWriterOptions(), new PprintWriterOptions())));

    [TestMethod]
    public void WriteRecord_MapAndArrayFieldsBarred_WritesMultiLineJsonBetweenBars() =>
        Assert.AreEqual(
            "+---+---------------------------------------------------------+------------+----+----+\n| a | m                                                       | r          | e  | f  |\n+---+---------------------------------------------------------+------------+----+----+\n| 1 | {\n  \"p|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n} | [1, \"b,c\"] | {} | [] |\n+---+---------------------------------------------------------+------------+----+----+\n",
            CollectionFields.Write(new PprintRecordWriter(new RecordWriterOptions(), new PprintWriterOptions { Barred = true })));
}
