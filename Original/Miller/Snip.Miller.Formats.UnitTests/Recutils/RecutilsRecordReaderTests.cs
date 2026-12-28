using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Recutils;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --irecutils --ojsonl cat</c> on the same input.</summary>
[TestClass]
public sealed class RecutilsRecordReaderTests
{
    [TestMethod]
    [DataRow("%rec: Book\n\nTitle: A\nAuthor: x\nAuthor: y\n", "{\"%rec\": \"Book\"}\n{\"Title\": \"A\", \"Author\": \"x\", \"Author_2\": \"y\"}\n")]
    [DataRow("a: x\n+ y\n+z\n+  w\n+\n", "{\"a\": \"x\\ny\\nz\\n w\\n\"}\n")]
    [DataRow("a:\n+ y\n", "{\"a\": \"y\"}\n")]
    [DataRow("a: hello \\\nworld\nb: 1\\\n\nc: 2\\\n", "{\"a\": \"hello world\", \"b\": 1}\n{\"c\": 2}\n")]
    [DataRow("a: 1\\\n+ 2\n", "{\"a\": \"1+ 2\"}\n")]
    [DataRow("a:\nb:  two\nc: \n: v\n", "{\"a\": \"\", \"b\": \" two\", \"c\": \"\", \"\": \"v\"}\n")]
    [DataRow("a: 1\r\nb: 2\r\n\r\nc: 3\r\n", "{\"a\": 1, \"b\": 2}\n{\"c\": 3}\n")]
    [DataRow("a: 1\\\r\n2\r\n", "{\"a\": 12}\n")]
    [DataRow("a: 1\r", "{\"a\": \"1\\r\"}\n")]
    [DataRow("a: 1\nb: 2", "{\"a\": 1, \"b\": 2}\n")]
    [DataRow("\n\n\na: 007\nb: 0x10\n\n\n", "{\"a\": \"007\", \"b\": 16}\n")]
    [DataRow("\ufeffa: 1\n", "{\"\ufeffa\": 1}\n")]
    [DataRow("a: 1\na_2: 9\na: 2\na: 3\n", "{\"a\": 1, \"a_2\": 9, \"a_3\": 2, \"a_4\": 3}\n")]
    [DataRow("", "")]
    [DataRow("\n\n", "")]
    public void ReadRecords_Stanzas_GivesAStanzaARecord(string input, string expected) => Assert.AreEqual(expected, Read(input));

    [TestMethod]
    [DataRow("a: 1\n\n# c\nb: 2\n", "mlr: recutils: missing \":\" field separator in line \"# c\"")]
    [DataRow("a: 1\n \n", "mlr: recutils: missing \":\" field separator in line \" \"")]
    [DataRow("\\\n", "mlr: recutils: missing \":\" field separator in line \"\"")]
    [DataRow("Foo:bar\n", "mlr: recutils: missing \": \" field separator in line \"Foo:bar\"")]
    [DataRow("+ x\n", "mlr: recutils: continuation line \"+ x\" has no preceding field in this record")]
    public void ReadRecords_LineThatIsNoField_ThrowsMillersMessage(string input, string message) =>
        Assert.AreEqual(message, Assert.ThrowsExactly<MillerFormatException>(() => Read(input)).Message);

    [TestMethod]
    public void ReadRecords_Arrays_CollectsTheValuesOfARepeatedName() =>
        Assert.AreEqual(
            "{\"a\": [1, 2, 3], \"a_2\": 9}\n",
            MillerFlagFormats.Cat("a: 1\na_2: 9\na: 2\na: 3\n", "--irecutils", "--recutils-arrays", "--ojsonl"));

    [TestMethod]
    public void ReadRecords_NoDedupeFieldNames_KeepsTheLastValueOfARepeatedName() =>
        Assert.AreEqual("{\"a\": 2}\n", MillerFlagFormats.Cat("a: 1\na: 2\n", "--irecutils", "--no-dedupe-field-names", "--ojsonl"));

    [TestMethod]
    [DataRow("--skip-comments", "")]
    [DataRow("--pass-comments", "#x\n#y\n#z\n")]
    public void ReadRecords_CommentFlags_LeavesCommentLinesOutOfTheRecords(string flag, string passed)
    {
        RecordReaderOptions options = new() { Comments = flag == "--pass-comments" ? CommentHandling.Pass : CommentHandling.Skip };
        using StringWriter comments = new();

        List<MillerMap> records = [.. new RecutilsRecordReader(options, arrays: false).ReadRecords(new StringReader("a: 1\n#x\nb: 2\n\n#y\n\nc: 3\n\n#z\n"), comments)];

        Assert.AreEqual((2, 2, passed), (records.Count, records[0].Count, comments.ToString()));
    }

    [TestMethod]
    public void ReadRecords_ErrorWhenTheRunGoesOn_LosesTheRestOfItsBatch()
    {
        RecordReaderOptions options = new() { RecordsPerBatch = 2, GoesOnAfterRowError = _ => true };

        List<MillerMap> records = [.. new RecutilsRecordReader(options, arrays: false).ReadRecords(new StringReader("bad\n\na: 1\n\nb: 2\n"), TextWriter.Null)];

        Assert.AreEqual("b", records.Single().Single().Key);
    }

    [TestMethod]
    public void ReadRecords_NullArguments_Throw()
    {
        RecutilsRecordReader reader = new(new RecordReaderOptions(), arrays: false);

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(TextReader.Null, null!));
    }

    private static string Read(string input) => MillerFlagFormats.Cat(input, "--irecutils", "--ojsonl");
}
