using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Nidx;

/// <summary>Each expected output was measured with mlr 6.24.0.</summary>
[TestClass]
public sealed class NidxRecordWriterTests
{
    [TestMethod]
    public void WriteRecord_ControlCharactersAsText_WritesThemAsTextWithoutColours()
    {
        NidxRecordWriter writer = new(new RecordWriterOptions { FieldText = new() { ControlCharactersAsText = true, Colours = new("<n>", "<v>") } });
        MillerMap record = new();
        record.Put("k", MillerValue.FromString("a\u001b\u0007\u007f\u009bb"));
        using StringWriter output = new();

        writer.WriteRecord(record, output);

        Assert.AreEqual("a^[^G^?\\u009bb\n", output.ToString());
    }

    [TestMethod]
    public void WriteRecord_NidxInput_WritesValuesJoinedBySpaces()
    {
        (string records, string comments) = RoundTrip.Run(
            new NidxRecordReader(new RecordReaderOptions { Comments = CommentHandling.Pass, CommentPrefix = "%%" }),
            new NidxRecordWriter(new RecordWriterOptions()),
            "  a   b\tc  \n\n%% x\nd  e\n");

        Assert.AreEqual(" a b c \n\nd e\n", records);
        Assert.AreEqual("%% x\n", comments);
    }

    [TestMethod]
    public void WriteRecord_DkvpInput_DropsNames()
    {
        (string records, _) = RoundTrip.Run(
            new DkvpRecordReader(new RecordReaderOptions()),
            new NidxRecordWriter(new RecordWriterOptions()),
            "a=1,b=2,c=3\nx=4,y\n\n#c1\nz=,=5,w=x=y\r\nlast=9");

        Assert.AreEqual("1 2 3\n4 y\n\n#c1\n 5 x=y\n9\n", records);
    }

    [TestMethod]
    public void WriteRecord_OfsAndOrs_WritesWithThem()
    {
        (string records, _) = RoundTrip.Run(
            new NidxRecordReader(new RecordReaderOptions()),
            new NidxRecordWriter(new RecordWriterOptions { FieldSeparator = SeparatorNames.Resolve("comma"), RecordSeparator = ";" }),
            "  a   b\tc  \n\n%% x\nd  e\n");

        Assert.AreEqual(",a,b,c,;;%%,x;d,e;", records);
    }

    [TestMethod]
    public void WriteRecord_NullRecord_Throws()
    {
        NidxRecordWriter writer = new(new RecordWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
    }

    [TestMethod]
    public void WriteRecord_NullOutput_Throws()
    {
        NidxRecordWriter writer = new(new RecordWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
    }

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_WritesMultiLineJson() =>
        Assert.AreEqual(
            "1 {\n  \"p|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n} [1, \"b,c\"] {} []\n",
            CollectionFields.Write(new NidxRecordWriter(new RecordWriterOptions())));
}
