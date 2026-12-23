using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Box;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Markdown;
using Snip.Miller.Formats.Nidx;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.Tsv;
using Snip.Miller.Formats.Xtab;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class RecordWriterCatalogueTests
{
    [TestMethod]
    [DataRow("a=1,b=x y\na=3,b=\n", "a,b\n1,x y\n3,\n", "--idkvp --ocsv")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a,b\n1,x y\n3,\n", "--idkvp --ocsvlite")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a\tb\n1\tx y\n3\t\n", "--idkvp --otsv")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a\tb\n1\tx y\n3\t\n", "--idkvp --otsvlite")]
    [DataRow("a=1,b=x y\na=3,b=\n", "[\n{\n  \"a\": 1,\n  \"b\": \"x y\"\n},\n{\n  \"a\": 3,\n  \"b\": \"\"\n}\n]\n", "--idkvp --ojson")]
    [DataRow("a=1,b=x y\na=3,b=\n", "{\"a\": 1, \"b\": \"x y\"}\n{\"a\": 3, \"b\": \"\"}\n", "--idkvp --ojsonl")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a=1,b=x y\na=3,b=\n", "--idkvp --odkvp")]
    [DataRow("a=1,b=x y\na=3,b=\n", "1 x y\n3 \n", "--idkvp --onidx")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a 1\nb x y\n\na 3\nb \n", "--idkvp --oxtab")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a b\n1 x y\n3 -\n", "--idkvp --opprint")]
    [DataRow("a=1,b=x y\na=3,b=\n", "| a | b |\n| --- | --- |\n| 1 | x y |\n| 3 |  |\n", "--idkvp --omd")]
    [DataRow("a=1,b=x y\na=3,b=\n", "| a | b |\n| --- | --- |\n| 1 | x y |\n| 3 |  |\n", "--idkvp --omarkdown")]
    [DataRow("a=1,b=x y\na=3,b=\n", "+-----+-------+\n| a=1 | b=x y |\n+-----+-------+\n| a=3 | b=    |\n+-----+-------+\n", "--idkvp --c2b")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a,b\n1,x y\n3,\n", "--idkvp -o csv")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a,b\n1,x y\n3,\n", "--idkvp -o csvlite")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a\tb\n1\tx y\n3\t\n", "--idkvp -o tsv")]
    [DataRow("a=1,b=x y\na=3,b=\n", "[\n{\n  \"a\": 1,\n  \"b\": \"x y\"\n},\n{\n  \"a\": 3,\n  \"b\": \"\"\n}\n]\n", "--idkvp -o json")]
    [DataRow("a=1,b=x y\na=3,b=\n", "{\"a\": 1, \"b\": \"x y\"}\n{\"a\": 3, \"b\": \"\"}\n", "--idkvp -o jsonl")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a=1,b=x y\na=3,b=\n", "--idkvp -o dkvp")]
    [DataRow("a=1,b=x y\na=3,b=\n", "1 x y\n3 \n", "--idkvp -o nidx")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a 1\nb x y\n\na 3\nb \n", "--idkvp -o xtab")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a b\n1 x y\n3 -\n", "--idkvp -o pprint")]
    [DataRow("a=1,b=x y\na=3,b=\n", "| a | b |\n| --- | --- |\n| 1 | x y |\n| 3 |  |\n", "--idkvp -o markdown")]
    [DataRow("a=1,b=x y\na=3,b=\n", "| a | b |\n| --- | --- |\n| 1 | x y |\n| 3 |  |\n", "--idkvp -o md")]
    [DataRow("a=1,b=x y\na=3,b=\n", "+---+-----+\n| a | b   |\n+---+-----+\n| 1 | x y |\n| 3 |     |\n+---+-----+\n", "--idkvp --opprint --barred")]
    [DataRow("a=1,b=x y\na=3,b=\n", "┌───┬─────┐\n│ a │ b   │\n├───┼─────┤\n│ 1 │ x y │\n│ 3 │     │\n└───┴─────┘\n", "--idkvp --opprint --barred-unicode")]
    [DataRow("a=1,b=x y\na=3,b=\n", "{\n  \"a\": 1,\n  \"b\": \"x y\"\n}\n{\n  \"a\": 3,\n  \"b\": \"\"\n}\n", "--idkvp --ojson --jvstack --no-jlistwrap")]
    [DataRow("a=1,b=x y\na=3,b=\n", "[\n{\"a\": 1, \"b\": \"x y\"},\n{\"a\": 3, \"b\": \"\"}\n]\n", "--idkvp --ojson --no-jvstack")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a,b\n1,x y\n3,\n", "--d2c")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a\tb\n1\tx y\n3\t\n", "--d2t")]
    [DataRow("a=1,b=x y\na=3,b=\n", "[\n{\n  \"a\": 1,\n  \"b\": \"x y\"\n},\n{\n  \"a\": 3,\n  \"b\": \"\"\n}\n]\n", "--d2j")]
    [DataRow("a=1,b=x y\na=3,b=\n", "1 x y\n3 \n", "--d2n")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a 1\nb x y\n\na 3\nb \n", "--d2x")]
    [DataRow("a=1,b=x y\na=3,b=\n", "a b\n1 x y\n3 -\n", "--d2p")]
    [DataRow("a=1,b=x y\na=3,b=\n", "+---+-----+\n| a | b   |\n+---+-----+\n| 1 | x y |\n| 3 |     |\n+---+-----+\n", "--d2b")]
    [DataRow("a=1,b=x y\na=3,b=\n", "| a | b |\n| --- | --- |\n| 1 | x y |\n| 3 |  |\n", "--d2m")]
    [DataRow("[]\n", "[\n]\n", "--json")]
    [DataRow("", "", "--json")]
    [DataRow("[]\n", "", "--ijson --ojsonl")]
    public void Create_ByTheFormatNameTheFlagsLeave_WritesAsMillerDoes(string input, string expected, string flags) =>
        Assert.AreEqual(expected, MillerFlagFormats.Cat(input, flags.Split(' ')));

    [TestMethod]
    [DataRow("csv", typeof(CsvRecordWriter))]
    [DataRow("csvlite", typeof(CsvLiteRecordWriter))]
    [DataRow("tsv", typeof(TsvRecordWriter))]
    [DataRow("json", typeof(JsonRecordWriter))]
    [DataRow("jsonl", typeof(JsonLinesRecordWriter))]
    [DataRow("dkvp", typeof(DkvpRecordWriter))]
    [DataRow("nidx", typeof(NidxRecordWriter))]
    [DataRow("xtab", typeof(XtabRecordWriter))]
    [DataRow("pprint", typeof(PprintRecordWriter))]
    [DataRow("markdown", typeof(MarkdownRecordWriter))]
    [DataRow("md", typeof(MarkdownRecordWriter))]
    [DataRow("box", typeof(BoxRecordWriter))]
    public void Create_PortedName_MakesThatFormatsWriter(string formatName, Type writerType) =>
        Assert.IsInstanceOfType(RecordWriterCatalogue.Create(formatName, new OutputFormatSettings()), writerType);

    [TestMethod]
    public void PortedAndNotYetPortedFormatNames_TogetherListEveryNameMillerAccepts() =>
        CollectionAssert.AreEquivalent(
            new[] { "csv", "csvlite", "tsv", "json", "jsonl", "dkvp", "nidx", "xtab", "pprint", "markdown", "md", "box", "dcf", "dkvpx", "recutils", "yaml" },
            RecordWriterCatalogue.PortedFormatNames.Concat(RecordWriterCatalogue.NotYetPortedFormatNames).ToArray());

    [TestMethod]
    public void Create_NameMillerKnowsButSnipHasNotPorted_ThrowsNotYetPorted()
    {
        foreach (string formatName in RecordWriterCatalogue.NotYetPortedFormatNames)
        {
            FormatNotYetPortedException error = Assert.ThrowsExactly<FormatNotYetPortedException>(() => RecordWriterCatalogue.Create(formatName, new OutputFormatSettings()));

            Assert.AreEqual(formatName, error.Message);
        }
    }

    /// <summary>Measured: <c>mlr -o usv cat</c> writes <c>mlr: output file format "usv" not found</c> and exits 1; <c>gen</c> is an input name only.</summary>
    [TestMethod]
    [DataRow("usv")]
    [DataRow("tsvlite")]
    [DataRow("gen")]
    [DataRow("nosuch")]
    public void Create_NameMillerDoesNotKnow_ThrowsMillersMessage(string formatName)
    {
        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => RecordWriterCatalogue.Create(formatName, new OutputFormatSettings()));

        Assert.AreEqual($"mlr: output file format \"{formatName}\" not found", error.Message);
    }

    [TestMethod]
    public void Create_TsvWithAnotherFieldSeparator_ThrowsMillersMessage()
    {
        OutputFormatSettings settings = new() { Writer = new RecordWriterOptions { FieldSeparator = ";" } };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => RecordWriterCatalogue.Create("tsv", settings));

        Assert.AreEqual("mlr: for TSV, OFS cannot be altered", error.Message);
    }

    [TestMethod]
    public void Create_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => RecordWriterCatalogue.Create(null!, new OutputFormatSettings()));
        Assert.ThrowsExactly<ArgumentNullException>(() => RecordWriterCatalogue.Create("csv", null!));
    }
}
