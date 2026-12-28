using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dcf;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ijson --odcf cat</c> on the same input.</summary>
[TestClass]
public sealed class DcfRecordWriterTests
{
    [TestMethod]
    [DataRow(
        "{\"a\":{\"x\":1},\"b\":[1,\"two\",[3,4],{}],\"c\":[],\"d\":{}}\n",
        "a: {\n   \"x\": 1\n }\nb: 1, two, [3, 4], {}\nc: \nd: {}\n\n")]
    [DataRow("{\"e\":\"l1\\nl2\\n\",\"f\":\"\",\"g\":1.50,\"h\":true}\n", "e: l1\n l2\n \nf: \ng: 1.50\nh: true\n\n")]
    [DataRow("{}\n{\"k k\":\"v\"}\n", "\nk k: v\n\n")]
    public void WriteRecord_Values_WritesAFieldALine(string json, string expected) =>
        Assert.AreEqual(expected, MillerFlagFormats.Cat(json, "--ijson", "--odcf"));

    [TestMethod]
    public void WriteRecord_ControlCharactersAsText_WritesThemAsText()
    {
        DcfRecordWriter writer = new(new RecordWriterOptions { FieldText = new FieldTextStyle { ControlCharactersAsText = true } });
        MillerMap record = new();
        record.Put("\u001bk", MillerValue.FromString("\u0001v\nw"));
        using StringWriter output = new();

        writer.WriteRecord(record, output);
        writer.EndOfStream(output);

        Assert.AreEqual("^[k: ^Av\n w\n\n", output.ToString());
    }

    [TestMethod]
    public void WriteRecord_NullArguments_Throw()
    {
        DcfRecordWriter writer = new(new RecordWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
    }
}
