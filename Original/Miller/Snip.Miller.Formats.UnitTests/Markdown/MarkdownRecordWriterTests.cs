using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Markdown;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --idkvp --omd [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class MarkdownRecordWriterTests
{
    private const string Blocks = "a=1,bbb=hello,c=\nx=3,y=4\nx=55555,y=\na=,bbb=z,c=w\n";
    private const string Numbers = "n=1,s=a,f=2.5\nn=-10,s=bb|c,f=x\nn=300,s=,f=0x1F\n";
    private const string Wide = "a=1|x,b=,c=3.5\na=-2,b=zz,c=é中\n";

    [TestMethod]
    public void WriteRecord_Blocks_WritesAHeaderPerBlock() =>
        Assert.AreEqual(
            "| a | bbb | c |\n| --- | --- | --- |\n| 1 | hello |  |\n\n| x | y |\n| --- | --- |\n| 3 | 4 |\n| 55555 |  |\n\n| a | bbb | c |\n| --- | --- | --- |\n|  | z | w |\n",
            Run(Blocks, new MarkdownWriterOptions()));

    [TestMethod]
    public void WriteRecord_BarInValue_EscapesIt() =>
        Assert.AreEqual("| n | s | f |\n| --- | --- | --- |\n| 1 | a | 2.5 |\n| -10 | bb\\|c | x |\n| 300 |  | 0x1F |\n", Run(Numbers, new MarkdownWriterOptions()));

    [TestMethod]
    public void WriteRecord_RightAlignNumeric_MarksTheFirstRecordsNumericColumns() =>
        Assert.AreEqual(
            "| n | s | f |\n| ---: | --- | ---: |\n| 1 | a | 2.5 |\n| -10 | bb\\|c | x |\n| 300 |  | 0x1F |\n",
            Run(Numbers, new MarkdownWriterOptions { RightAlignNumeric = true }));

    [TestMethod]
    public void WriteRecord_Ors_EndsEveryLineWithIt()
    {
        (string records, _) = RoundTrip.Run(
            new DkvpRecordReader(new RecordReaderOptions()),
            new MarkdownRecordWriter(new RecordWriterOptions { RecordSeparator = ";" }, new MarkdownWriterOptions()),
            Blocks);

        Assert.AreEqual(
            "| a | bbb | c |;| --- | --- | --- |;| 1 | hello |  |;;| x | y |;| --- | --- |;| 3 | 4 |;| 55555 |  |;;| a | bbb | c |;| --- | --- | --- |;|  | z | w |;",
            records);
    }

    [TestMethod]
    public void WriteRecord_Aligned_PadsEachBlocksColumns() =>
        Assert.AreEqual(
            "| a   | bbb   | c   |\n| --- | ---   | --- |\n| 1   | hello |     |\n\n| x     | y   |\n| ---   | --- |\n| 3     | 4   |\n| 55555 |     |\n\n| a   | bbb | c   |\n| --- | --- | --- |\n|     | z   | w   |\n",
            Run(Blocks, new MarkdownWriterOptions { Aligned = true }));

    [TestMethod]
    public void WriteRecord_AlignedRightAlignNumeric_PadsAllNumericColumnsOnTheLeft() =>
        Assert.AreEqual(
            "|    n | s     | f    |\n| ---: | ---   | ---  |\n|    1 | a     | 2.5  |\n|  -10 | bb\\|c | x    |\n|  300 |       | 0x1F |\n",
            Run(Numbers, new MarkdownWriterOptions { Aligned = true, RightAlignNumeric = true }));

    [TestMethod]
    public void WriteRecord_AlignedWide_CountsWideCharactersTwice() =>
        Assert.AreEqual(
            "| a    | b   | c   |\n| ---  | --- | --- |\n| 1\\|x |     | 3.5 |\n| -2   | zz  | é中 |\n",
            Run(Wide, new MarkdownWriterOptions { Aligned = true }));

    [TestMethod]
    public void EndOfStream_NothingHeld_WritesNothing()
    {
        MarkdownRecordWriter writer = new(new RecordWriterOptions(), new MarkdownWriterOptions { Aligned = true });
        using StringWriter output = new();

        writer.EndOfStream(output);

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void Constructor_NullMarkdownOptions_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new MarkdownRecordWriter(new RecordWriterOptions(), null!));

    [TestMethod]
    public void WriteRecord_NullRecord_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new MarkdownRecordWriter(new RecordWriterOptions(), new MarkdownWriterOptions()).WriteRecord(null!, TextWriter.Null));

    [TestMethod]
    public void WriteRecord_NullOutput_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new MarkdownRecordWriter(new RecordWriterOptions(), new MarkdownWriterOptions()).WriteRecord(new MillerMap(), null!));

    [TestMethod]
    public void EndOfStream_NullOutput_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new MarkdownRecordWriter(new RecordWriterOptions(), new MarkdownWriterOptions()).EndOfStream(null!));

    private static string Run(string input, MarkdownWriterOptions options) =>
        RoundTrip.Run(new DkvpRecordReader(new RecordReaderOptions()), new MarkdownRecordWriter(new RecordWriterOptions(), options), input).Records;

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_EscapesBarsInTheJson() =>
        Assert.AreEqual(
            "| a | m | r | e | f |\n| --- | --- | --- | --- | --- |\n| 1 | {\n  \"p\\|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n} | [1, \"b,c\"] | {} | [] |\n",
            CollectionFields.Write(new MarkdownRecordWriter(new RecordWriterOptions(), new MarkdownWriterOptions())));

    [TestMethod]
    public void WriteRecord_MapAndArrayFieldsAligned_PadsByTheWholeJsonsWidth() =>
        Assert.AreEqual(
            "| a   | m                                                        | r          | e   | f   |\n| --- | ---                                                      | ---        | --- | --- |\n| 1   | {\n  \"p\\|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n} | [1, \"b,c\"] | {}  | []  |\n",
            CollectionFields.Write(new MarkdownRecordWriter(new RecordWriterOptions(), new MarkdownWriterOptions { Aligned = true })));
}
