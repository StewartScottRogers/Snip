using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>Each expected record was measured with mlr 6.24.0: <c>mlr -i dkvpx --ojson [flags] cat</c> on the same input.</summary>
[TestClass]
public sealed class DkvpxRecordReaderTests
{
    [TestMethod]
    [DataRow("\"x,y\"=\"a,b\",z=3,\"q\"\"r\"=\"1\"\n", "<x,y:a,b><z:3><q\"r:1>")]
    [DataRow("a=\"b\"c,d=e=f,\"g\"h=1\n", "<a:bc><d:e=f><gh:1>")]
    [DataRow("a=1,,b=2,\n", "<a:1><2:><b:2>")]
    [DataRow(",\n=\n=5,\"\"=6\n", "<1:>|<1:>|<1:5><2:6>")]
    [DataRow("\"\"\n", "")]
    [DataRow("a=1,a=2,2,x\n", "<a:2><3:2><4:x>")]
    [DataRow("a=1,a_2=5,a=3\n", "<a:3><a_2:5>")]
    [DataRow("\n\n", "|")]
    [DataRow("\r\n", "")]
    [DataRow("\r", "")]
    [DataRow("a=1\rb=2\n", "<a:1\rb=2>")]
    [DataRow("a=1,b=2", "<a:1><b:2>")]
    [DataRow("a=\"x\r\ny\",b=1\r\n\r\nc=2\r", "<a:x\ny><b:1>||<c:2>")]
    [DataRow("a=\U0001F600=b\n", "<a:\U0001F600=b>")]
    public void ReadRecords_Defaults_ReadsAsMillerDoes(string input, string expected) =>
        Assert.AreEqual(expected, Read(input, new RecordReaderOptions()));

    [TestMethod]
    [DataRow("\"open=1\n", "<1:open=1\n>")]
    [DataRow("a=\"", "<a:>")]
    [DataRow("\"", "")]
    [DataRow("a=\"x\"", "<a:x>")]
    [DataRow("a=\"x\"\"", "<a:x\">")]
    [DataRow("a=\"x\r", "<a:x>")]
    [DataRow("a=\"x\n\ny\n\",b=1\n", "<a:x\ny\n><b:1>")]
    public void ReadRecords_QuotedStretch_TakesLineFeedsButNoneFromAnEmptyLine(string input, string expected) =>
        Assert.AreEqual(expected, Read(input, new RecordReaderOptions()));

    [TestMethod]
    [DataRow("")]
    [DataRow("\uFEFF")]
    public void ReadRecords_NothingButAByteOrderMark_ReadsNoRecord(string input) =>
        Assert.AreEqual(0, new DkvpxRecordReader(new RecordReaderOptions()).ReadRecords(new StringReader(input), TextWriter.Null).Count());

    [TestMethod]
    public void ReadRecords_ByteOrderMark_IsDroppedFromTheFirstLineOnly() =>
        Assert.AreEqual("<a:1>|<\uFEFFb:2>", Read("\uFEFFa=1\n\uFEFFb=2\n", new RecordReaderOptions()));

    [TestMethod]
    [DataRow("a:1;b:2\n", ";", ":", "<a:1><b:2>")]
    [DataRow("a\U0001F6001\u00e9b\U0001F6002\n", "\u00e9", "\U0001F600", "<a:1><b:2>")]
    [DataRow("a=1\"b=2\n", "\"", "=", "<a:1b=2\n>")]
    [DataRow("a=1\nb=2\n", "\n", "=", "<a:1>|<b:2>")]
    public void ReadRecords_OtherSeparators_SplitsAtThem(string input, string field, string pair, string expected) =>
        Assert.AreEqual(expected, Read(input, new RecordReaderOptions { FieldSeparator = field, PairSeparator = pair }));

    [TestMethod]
    [DataRow(CommentHandling.Skip, "#")]
    [DataRow(CommentHandling.Pass, "#")]
    public void ReadRecords_Comments_LeavesThemOutWhereARecordStarts(CommentHandling handling, string prefix)
    {
        using StringWriter comments = new();
        DkvpxRecordReader reader = new(new RecordReaderOptions { Comments = handling, CommentPrefix = prefix });

        string records = Render(reader.ReadRecords(new StringReader("#c\na=\"\n#x\ny\"\n#\n#"), comments));

        Assert.AreEqual("<a:#x\ny>", records);
        Assert.AreEqual(string.Empty, comments.ToString());
    }

    [TestMethod]
    [DataRow("xz", "xq=1\n", "<xq:1>")]
    [DataRow("\u00e9", "\u00e9=1\n", "<\u00e9:1>")]
    [DataRow("", "a=1\n", "<a:1>")]
    [DataRow("\n", "\n", "")]
    public void ReadRecords_CommentPrefixNotOfOneByte_OrAnEmptyLine_IsData(string prefix, string input, string expected) =>
        Assert.AreEqual(expected, Read(input, new RecordReaderOptions { Comments = CommentHandling.Skip, CommentPrefix = prefix }));

    [TestMethod]
    [DataRow("\r\n")]
    [DataRow("\n")]
    public void Constructor_LineEndingRecordSeparator_IsTaken(string recordSeparator) =>
        Assert.AreEqual("<a:1>", Read("a=1\n", new RecordReaderOptions { RecordSeparator = recordSeparator }));

    [TestMethod]
    [DataRow(";", ",", "=", "IRS cannot be altered; LF vs CR/LF is autodetected")]
    [DataRow(";", "", "", "IRS cannot be altered; LF vs CR/LF is autodetected")]
    [DataRow("\n", ";;", "::", "IFS can only be a single character")]
    [DataRow("\n", "", "=", "IFS can only be a single character")]
    [DataRow("\n", ",", "::", "IPS can only be a single character")]
    [DataRow("\n", ",", "", "IPS can only be a single character")]
    public void Constructor_SeparatorMillerRefuses_ThrowsMillersMessage(string record, string field, string pair, string message)
    {
        RecordReaderOptions options = new() { RecordSeparator = record, FieldSeparator = field, PairSeparator = pair };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => new DkvpxRecordReader(options));

        Assert.AreEqual("mlr: for DKVPX, " + message, error.Message);
    }

    [TestMethod]
    public void ReadRecords_QuoteLeftOpenOnAHugeInput_ReadsItAllAsOneField()
    {
        StringBuilder input = new("a=\"");
        for (int line = 0; line < 200_000; line++)
        {
            input.Append("b=2,\"\"c\n");
        }

        MillerMap record = new DkvpxRecordReader(new RecordReaderOptions()).ReadRecords(new StringReader(input.ToString()), TextWriter.Null).Single();

        CollectionAssert.AreEqual(new[] { "a" }, record.Names.ToArray());
        Assert.AreEqual(200_000 * "b=2,\"c\n".Length, FieldValueText.Of(record.Single().Value).Length);
    }

    [TestMethod]
    [DataRow("a=123456789\n")]
    [DataRow("\"1234\n5678\n\"")]
    [DataRow("a=\"1234\n5678\n\"")]
    public void ReadRecords_TextLongerThanAStringHolds_ThrowsInsteadOfGrowing(string input)
    {
        DkvpxRecordReader reader = new(new RecordReaderOptions()) { LongestText = 8 };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(new StringReader(input), TextWriter.Null).Count());

        Assert.AreEqual("mlr: the input holds a text of more than 8 characters, which is too long.", error.Message);
    }

    [TestMethod]
    public void ReadRecords_InputThatFails_EndsThere() =>
        Assert.AreEqual("<a:1><b:2>", Render(new DkvpxRecordReader(new RecordReaderOptions()).ReadRecords(new FailingReader("a=1,b=2"), TextWriter.Null)));

    [TestMethod]
    public void ReadRecords_NullArguments_ThrowAtTheCall()
    {
        DkvpxRecordReader reader = new(new RecordReaderOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(TextReader.Null, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new DkvpxRecordReader(null!));
    }

    private static string Read(string input, RecordReaderOptions options) =>
        Render(new DkvpxRecordReader(options).ReadRecords(new StringReader(input), TextWriter.Null));

    private static string Render(IEnumerable<MillerMap> records) =>
        string.Join('|', records.Select(record => string.Concat(record.Select(field => $"<{field.Key}:{FieldValueText.Of(field.Value)}>"))));

    /// <summary>Gives its text and then fails, as damaged compressed data does.</summary>
    private sealed class FailingReader(string text) : TextReader
    {
        private int at;

        public override int Read() => this.at < text.Length ? text[this.at++] : throw new IOException("damaged");
    }
}
