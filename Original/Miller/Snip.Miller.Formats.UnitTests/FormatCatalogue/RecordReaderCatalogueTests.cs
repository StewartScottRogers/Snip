using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Box;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Formats.Gen;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Markdown;
using Snip.Miller.Formats.Nidx;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.Tsv;
using Snip.Miller.Formats.Xtab;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class RecordReaderCatalogueTests
{
    [TestMethod]
    [DataRow("a,b\n1,\"x y\"\n", "{\"a\": 1, \"b\": \"x y\"}\n", "--icsv --ojsonl")]
    [DataRow("a,b\n1,\"x y\"\n", "{\"a\": 1, \"b\": \"x y\"}\n", "-i csv --ojsonl")]
    [DataRow("a,b\n1,\"x y\"\n", "a,b\n1,x y\n", "--io csv")]
    [DataRow("a,b\n1,\"x y\"\n", "a,b\n1,x y\n", "--csv")]
    [DataRow("a,b\n1,\"x y\"\n", "a,b\n1,x y\n", "-c")]
    [DataRow("a,b\n1,\"x y\"\n", "a,b\n1,x y\n", "--c2c")]
    [DataRow("a,b\n1,\"x y\"\n", "{\"a\": 1, \"b\": \"x y\"}\n", "--c2l")]
    [DataRow("a,b\n1,\"x y\"\n", "{\"a\": 1, \"b\": \"\\\"x y\\\"\"}\n", "--icsvlite --ojsonl")]
    [DataRow("a,b\n1,\"x y\"\n", "{\"a\": 1, \"b\": \"\\\"x y\\\"\"}\n", "-i csvlite --ojsonl")]
    [DataRow("a,b\n1,\"x y\"\n", "a,b\n1,\"x y\"\n", "--csvlite")]
    [DataRow("a,b\n1,\"x y\"\n", "a,b\n1,\"x y\"\n", "--io csvlite")]
    [DataRow("a\tb\n1\tx\\ty\n", "{\"a\": 1, \"b\": \"x\\\\ty\"}\n", "--itsvlite --ojsonl")]
    [DataRow("a\tb\n1\tx\\ty\n", "a\tb\n1\tx\\ty\n", "--tsvlite")]
    [DataRow("a\tb\n1\tx\\ty\n", "{\"a\": 1, \"b\": \"x\\ty\"}\n", "--itsv --ojsonl")]
    [DataRow("a\tb\n1\tx\\ty\n", "{\"a\": 1, \"b\": \"x\\ty\"}\n", "-i tsv --ojsonl")]
    [DataRow("a\tb\n1\tx\\ty\n", "a\tb\n1\tx\\ty\n", "--tsv")]
    [DataRow("a\tb\n1\tx\\ty\n", "a\tb\n1\tx\\ty\n", "-t")]
    [DataRow("a\tb\n1\tx\\ty\n", "a\tb\n1\tx\\ty\n", "--t2t")]
    [DataRow("a\tb\n1\tx\\ty\n", "a\tb\n1\tx\\ty\n", "--io tsv")]
    [DataRow("a\tb\n1\tx\\ty\n", "{\"a\": 1, \"b\": \"x\\ty\"}\n", "--t2l")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}\n", "{\"a\": 1, \"b\": {\"c\": 2}}\n", "--ijson --ojsonl")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}\n", "{\"a\": 1, \"b\": {\"c\": 2}}\n", "-i json --ojsonl")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}\n", "[\n{\n  \"a\": 1,\n  \"b\": {\n    \"c\": 2\n  }\n}\n]\n", "--json")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}\n", "[\n{\n  \"a\": 1,\n  \"b\": {\n    \"c\": 2\n  }\n}\n]\n", "-j")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}\n", "[\n{\n  \"a\": 1,\n  \"b\": {\n    \"c\": 2\n  }\n}\n]\n", "--j2j")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}\n", "[\n{\n  \"a\": 1,\n  \"b\": {\n    \"c\": 2\n  }\n}\n]\n", "--io json")]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}\n", "{\"a\": 1, \"b\": {\"c\": 2}}\n", "--j2l")]
    [DataRow("{\"a\":1}\n{\"a\":2}\n", "{\"a\": 1}\n{\"a\": 2}\n", "--ijsonl --ojsonl")]
    [DataRow("{\"a\":1}\n{\"a\":2}\n", "{\"a\": 1}\n{\"a\": 2}\n", "--jsonl")]
    [DataRow("{\"a\":1}\n{\"a\":2}\n", "{\"a\": 1}\n{\"a\": 2}\n", "--l2l")]
    [DataRow("{\"a\":1}\n{\"a\":2}\n", "[\n{\n  \"a\": 1\n},\n{\n  \"a\": 2\n}\n]\n", "--l2j")]
    [DataRow("a=1,b=2\n", "{\"a\": 1, \"b\": 2}\n", "--idkvp --ojsonl")]
    [DataRow("a=1,b=2\n", "{\"a\": 1, \"b\": 2}\n", "-i dkvp --ojsonl")]
    [DataRow("a=1,b=2\n", "a=1,b=2\n", "--dkvp")]
    [DataRow("a=1,b=2\n", "a=1,b=2\n", "--d2d")]
    [DataRow("a=1,b=2\n", "a=1,b=2\n", "--io dkvp")]
    [DataRow("a=1,b=2\n", "{\"a\": 1, \"b\": 2}\n", "--d2l")]
    [DataRow("x  y\n", "{\"1\": \"x\", \"2\": \"y\"}\n", "--inidx --ojsonl")]
    [DataRow("x  y\n", "{\"1\": \"x\", \"2\": \"y\"}\n", "-i nidx --ojsonl")]
    [DataRow("x  y\n", "x y\n", "--nidx")]
    [DataRow("x  y\n", "x y\n", "--n2n")]
    [DataRow("x  y\n", "x y\n", "--io nidx")]
    [DataRow("x  y\n", "{\"1\": \"x\", \"2\": \"y\"}\n", "--n2l")]
    [DataRow("x  y\n", "x y\n", "-p")]
    [DataRow("x\ty\n", "x\ty\n", "-T")]
    [DataRow("a 1\nb 2\n\na 3\nb 4\n", "{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", "--ixtab --ojsonl")]
    [DataRow("a 1\nb 2\n\na 3\nb 4\n", "{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", "-i xtab --ojsonl")]
    [DataRow("a 1\nb 2\n\na 3\nb 4\n", "a 1\nb 2\n\na 3\nb 4\n", "--xtab")]
    [DataRow("a 1\nb 2\n\na 3\nb 4\n", "a 1\nb 2\n\na 3\nb 4\n", "--x2x")]
    [DataRow("a 1\nb 2\n\na 3\nb 4\n", "a 1\nb 2\n\na 3\nb 4\n", "--io xtab")]
    [DataRow("a 1\nb 2\n\na 3\nb 4\n", "{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", "--x2l")]
    [DataRow("a   b\n1   -\n", "{\"a\": 1, \"b\": \"\"}\n", "--ipprint --ojsonl")]
    [DataRow("a   b\n1   -\n", "{\"a\": 1, \"b\": \"\"}\n", "-i pprint --ojsonl")]
    [DataRow("a   b\n1   -\n", "a b\n1 -\n", "--pprint")]
    [DataRow("a   b\n1   -\n", "a b\n1 -\n", "--p2p")]
    [DataRow("a   b\n1   -\n", "a b\n1 -\n", "--io pprint")]
    [DataRow("a   b\n1   -\n", "{\"a\": 1, \"b\": \"\"}\n", "--p2l")]
    [DataRow("+---+---+\n| a | b |\n+---+---+\n| 1 | 2 |\n+---+---+\n", "{\"a\": 1, \"b\": 2}\n", "--ipprint --barred-input --ojsonl")]
    [DataRow("+---+---+\n| a | b |\n+---+---+\n| 1 | 2 |\n+---+---+\n", "+---+---+\n| a | b |\n+---+---+\n| 1 | 2 |\n+---+---+\n", "--pprint --barred-input --barred")]
    [DataRow("| a | b |\n| --- | --- |\n| 1 | 2 |\n", "{\"a\": 1, \"b\": 2}\n", "--imd --ojsonl")]
    [DataRow("| a | b |\n| --- | --- |\n| 1 | 2 |\n", "{\"a\": 1, \"b\": 2}\n", "--imarkdown --ojsonl")]
    [DataRow("| a | b |\n| --- | --- |\n| 1 | 2 |\n", "{\"a\": 1, \"b\": 2}\n", "-i md --ojsonl")]
    [DataRow("| a | b |\n| --- | --- |\n| 1 | 2 |\n", "{\"a\": 1, \"b\": 2}\n", "-i markdown --ojsonl")]
    [DataRow("| a | b |\n| --- | --- |\n| 1 | 2 |\n", "| a | b |\n| --- | --- |\n| 1 | 2 |\n", "--md")]
    [DataRow("| a | b |\n| --- | --- |\n| 1 | 2 |\n", "| a | b |\n| --- | --- |\n| 1 | 2 |\n", "--markdown")]
    [DataRow("| a | b |\n| --- | --- |\n| 1 | 2 |\n", "| a | b |\n| --- | --- |\n| 1 | 2 |\n", "--io markdown")]
    [DataRow("| a | b |\n| --- | --- |\n| 1 | 2 |\n", "{\"a\": 1, \"b\": 2}\n", "--m2l")]
    public void Create_ByTheFormatNameTheFlagsLeave_ReadsAsMillerDoes(string input, string expected, string flags) =>
        Assert.AreEqual(expected, MillerFlagFormats.Cat(input, flags.Split(' ')));

    [TestMethod]
    [DataRow("csv", typeof(CsvRecordReader))]
    [DataRow("csvlite", typeof(CsvLiteRecordReader))]
    [DataRow("tsv", typeof(TsvRecordReader))]
    [DataRow("json", typeof(JsonRecordReader))]
    [DataRow("dkvp", typeof(DkvpRecordReader))]
    [DataRow("nidx", typeof(NidxRecordReader))]
    [DataRow("xtab", typeof(XtabRecordReader))]
    [DataRow("pprint", typeof(PprintRecordReader))]
    [DataRow("markdown", typeof(MarkdownRecordReader))]
    [DataRow("md", typeof(MarkdownRecordReader))]
    [DataRow("box", typeof(BoxRecordReader))]
    [DataRow("dkvpx", typeof(Snip.Miller.Formats.Dkvpx.DkvpxRecordReader))]
    [DataRow("gen", typeof(GenRecordReader))]
    public void Create_PortedName_MakesThatFormatsReader(string formatName, Type readerType) =>
        Assert.IsInstanceOfType(RecordReaderCatalogue.Create(formatName, new InputFormatSettings()), readerType);

    [TestMethod]
    public void Create_PprintWithFixedWidthColumns_MakesTheFixedWidthReader() =>
        Assert.IsInstanceOfType<FixedWidthRecordReader>(
            RecordReaderCatalogue.Create("pprint", new InputFormatSettings { FixedWidthColumns = new FixedWidthColumns("left-align") }));

    [TestMethod]
    public void PortedAndNotYetPortedFormatNames_TogetherListEveryNameMillerAccepts() =>
        CollectionAssert.AreEquivalent(
            new[] { "csv", "csvlite", "tsv", "json", "dkvp", "nidx", "xtab", "pprint", "markdown", "md", "box", "dcf", "dkvpx", "gen", "recutils", "yaml" },
            RecordReaderCatalogue.PortedFormatNames.Concat(RecordReaderCatalogue.NotYetPortedFormatNames).ToArray());

    [TestMethod]
    public void Create_NameMillerKnowsButSnipHasNotPorted_ThrowsNotYetPorted()
    {
        foreach (string formatName in RecordReaderCatalogue.NotYetPortedFormatNames)
        {
            FormatNotYetPortedException error = Assert.ThrowsExactly<FormatNotYetPortedException>(() => RecordReaderCatalogue.Create(formatName, new InputFormatSettings()));

            Assert.AreEqual(formatName, error.Message);
        }
    }

    /// <summary>Measured: <c>mlr -i usv cat</c> writes <c>mlr: unrecognized input format "usv"</c> and exits 1; names are case-sensitive and <c>jsonl</c> is an output name only.</summary>
    [TestMethod]
    [DataRow("usv")]
    [DataRow("tsvlite")]
    [DataRow("jsonl")]
    [DataRow("CSV")]
    public void Create_NameMillerDoesNotKnow_ThrowsMillersMessage(string formatName)
    {
        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => RecordReaderCatalogue.Create(formatName, new InputFormatSettings()));

        Assert.AreEqual($"mlr: unrecognized input format \"{formatName}\"", error.Message);
    }

    [TestMethod]
    public void Create_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => RecordReaderCatalogue.Create(null!, new InputFormatSettings()));
        Assert.ThrowsExactly<ArgumentNullException>(() => RecordReaderCatalogue.Create("csv", null!));
    }
}
