using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Pprint;

namespace Snip.Miller.Formats.Box;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --idkvp --obox [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class BoxRecordWriterTests
{
    private const string Blocks = "a=1,bbb=,c=x│y\na=pan,bbb=0xff,c=\nz=3,名=日本\n";

    [TestMethod]
    public void WriteRecord_Blocks_RulesOffEveryRowAndEscapesBars() =>
        Assert.AreEqual(
            """
            ┌─────┬──────┬──────┐
            │ a   │ bbb  │ c    │
            ├─────┼──────┼──────┤
            │ 1   │      │ x\│y │
            ├─────┼──────┼──────┤
            │ pan │ 0xff │      │
            └─────┴──────┴──────┘

            ┌───┬──────┐
            │ z │ 名   │
            ├───┼──────┤
            │ 3 │ 日本 │
            └───┴──────┘

            """.ReplaceLineEndings("\n"),
            Run(Blocks, new PprintWriterOptions()));

    [TestMethod]
    public void WriteRecord_Headerless_KeepsTheTopRule() =>
        Assert.AreEqual(
            """
            ┌─────┬──────┬──────┐
            │ 1   │      │ x\│y │
            ├─────┼──────┼──────┤
            │ pan │ 0xff │      │
            └─────┴──────┴──────┘

            ┌───┬──────┐
            │ 3 │ 日本 │
            └───┴──────┘

            """.ReplaceLineEndings("\n"),
            Run(Blocks, new PprintWriterOptions { HeaderlessOutput = true }));

    [TestMethod]
    public void WriteRecord_Right_RightAlignsEveryColumn() =>
        Assert.AreEqual(
            """
            ┌─────┬──────┬──────┐
            │   a │  bbb │    c │
            ├─────┼──────┼──────┤
            │   1 │      │ x\│y │
            ├─────┼──────┼──────┤
            │ pan │ 0xff │      │
            └─────┴──────┴──────┘

            ┌───┬──────┐
            │ z │   名 │
            ├───┼──────┤
            │ 3 │ 日本 │
            └───┴──────┘

            """.ReplaceLineEndings("\n"),
            Run(Blocks, new PprintWriterOptions { RightAlignAll = true }));

    [TestMethod]
    public void WriteRecord_RightAlignNumeric_RightAlignsNumbers() =>
        Assert.AreEqual(
            "┌─────┐\n│ a   │\n├─────┤\n│   1 │\n├─────┤\n│ pan │\n└─────┘\n",
            Run("a=1\na=pan\n", new PprintWriterOptions { RightAlignNumeric = true }));

    [TestMethod]
    public void WriteRecord_Barred_IsStillBox() =>
        Assert.AreEqual("┌───┐\n│ a │\n├───┤\n│ 1 │\n└───┘\n", Run("a=1\n", new PprintWriterOptions { Barred = true }));

    [TestMethod]
    public void WriteRecord_BarInName_IsNotEscaped() =>
        Assert.AreEqual("┌─────┐\n│ a│b │\n├─────┤\n│ 1   │\n└─────┘\n", Run("a│b=1\n", new PprintWriterOptions()));

    [TestMethod]
    public void WriteRecord_Separators_PadBarsAndEndLines() =>
        Assert.AreEqual(
            "┌───┐;│XzX│;├───┤;│X3X│;└───┘;",
            RoundTrip.Run(
                new DkvpRecordReader(new RecordReaderOptions()),
                new BoxRecordWriter(new RecordWriterOptions { FieldSeparator = "X", RecordSeparator = ";" }, new PprintWriterOptions()),
                "z=3\n").Records);

    [TestMethod]
    public void Constructor_NullPprintOptions_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new BoxRecordWriter(new RecordWriterOptions(), null!));

    private static string Run(string input, PprintWriterOptions options) =>
        RoundTrip.Run(new DkvpRecordReader(new RecordReaderOptions()), new BoxRecordWriter(new RecordWriterOptions(), options), input).Records;

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_EscapesBoxBarsInTheJson() =>
        Assert.AreEqual(
            "┌───┬──────────────────────────────────────────────────────────┬────────────┬────┬────┐\n│ a │ m                                                        │ r          │ e  │ f  │\n├───┼──────────────────────────────────────────────────────────┼────────────┼────┼────┤\n│ 1 │ {\n  \"p|q\": \"\\│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n} │ [1, \"b,c\"] │ {} │ [] │\n└───┴──────────────────────────────────────────────────────────┴────────────┴────┴────┘\n",
            CollectionFields.Write(new BoxRecordWriter(new RecordWriterOptions(), new PprintWriterOptions())));
}
