using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr -o dkvpx [flags] cat</c> on a record with the same fields.</summary>
[TestClass]
public sealed class DkvpxRecordWriterTests
{
    [TestMethod]
    [DataRow("a b", "x,y", "a b=\"x,y\"\n")]
    [DataRow("c", "a=b", "c=\"a=b\"\n")]
    [DataRow("q\"q", " lead", "\"q\"\"q\"= lead\n")]
    [DataRow("n\nl", "c\rr", "\"n\nl\"=\"c\rr\"\n")]
    [DataRow("x", "", "x=\n")]
    [DataRow("x", "y\t;:", "x=y\t;:\n")]
    public void WriteRecord_Defaults_QuotesWhatMillerQuotes(string name, string value, string expected) =>
        Assert.AreEqual(expected, Write(new RecordWriterOptions(), (name, value)));

    [TestMethod]
    [DataRow(";", ":", "a:\"1;x\";b:\"2:y\"")]
    [DataRow(";", ";;", "a;;\"1;x\";b;;2:y")]
    [DataRow("", "=", "\"a\"=\"1;x\"\"b\"=\"2:y\"")]
    public void WriteRecord_OtherSeparators_QuotesWhatHoldsThem(string field, string pair, string expected)
    {
        string written = Write(new RecordWriterOptions { FieldSeparator = field, PairSeparator = pair, RecordSeparator = string.Empty }, ("a", "1;x"), ("b", "2:y"));

        Assert.AreEqual(expected, written);
    }

    [TestMethod]
    public void WriteRecord_EmptyRecord_WritesTheRecordSeparatorAlone() =>
        Assert.AreEqual("\n", Write(new RecordWriterOptions()));

    [TestMethod]
    public void WriteRecord_ControlCharactersAsText_QuotesTheTextThatIsWritten() =>
        Assert.AreEqual(
            "a=\"^\\,\"\n",
            Write(new RecordWriterOptions { FieldText = new FieldTextStyle { ControlCharactersAsText = true } }, ("a", "\u001c,")));

    [TestMethod]
    public void EndOfStream_WritesNothing()
    {
        using StringWriter output = new();

        new DkvpxRecordWriter(new RecordWriterOptions()).EndOfStream(output);

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void WriteRecord_NullArguments_Throw()
    {
        DkvpxRecordWriter writer = new(new RecordWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
    }

    private static string Write(RecordWriterOptions options, params (string Name, string Value)[] fields)
    {
        MillerMap record = new();
        foreach ((string name, string value) in fields)
        {
            record.Put(name, MillerValue.InferFromText(value));
        }

        using StringWriter output = new();
        new DkvpxRecordWriter(options).WriteRecord(record, output);
        return output.ToString();
    }
}
