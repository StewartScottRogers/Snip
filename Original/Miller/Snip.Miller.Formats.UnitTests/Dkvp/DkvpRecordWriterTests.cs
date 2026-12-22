using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvp;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --idkvp --odkvp [flags] cat</c>.</summary>
[TestClass]
public sealed class DkvpRecordWriterTests
{
    private const string Input = "a=1,b=2,c=3\nx=4,y\n\n#c1\nz=,=5,w=x=y\r\nlast=9";

    [TestMethod]
    [DataRow("semicolon", "colon", "lf", "a:1;b:2;c:3\nx:4;2:y\n\n1:#c1\nz:;:5;w:x=y\nlast:9\n")]
    [DataRow("tab", "equals", "newline", "a=1\tb=2\tc=3\nx=4\t2=y\n\n1=#c1\nz=\t=5\tw=x=y\nlast=9\n")]
    [DataRow("comma", "=", "crlf", "a=1,b=2,c=3\r\nx=4,2=y\r\n\r\n1=#c1\r\nz=,=5,w=x=y\r\nlast=9\r\n")]
    public void WriteRecord_Separators_WritesWithThem(string ofs, string ops, string ors, string expected)
    {
        RecordWriterOptions options = new()
        {
            FieldSeparator = SeparatorNames.Resolve(ofs),
            PairSeparator = SeparatorNames.Resolve(ops),
            RecordSeparator = SeparatorNames.Resolve(ors),
        };

        (string records, _) = RoundTrip.Run(new DkvpRecordReader(new RecordReaderOptions()), new DkvpRecordWriter(options), Input);

        Assert.AreEqual(expected, records);
    }

    [TestMethod]
    public void WriteRecord_EmptyRecord_WritesRecordSeparatorAlone()
    {
        DkvpRecordWriter writer = new(new RecordWriterOptions());
        using StringWriter output = new();

        writer.WriteRecord(new MillerMap(), output);
        writer.EndOfStream(output);

        Assert.AreEqual("\n", output.ToString());
    }

    [TestMethod]
    public void WriteRecord_ComputedValues_WritesTheirOutputText()
    {
        DkvpRecordWriter writer = new(new RecordWriterOptions());
        MillerMap record = new();
        record.Put("i", MillerValue.FromInt(32));
        record.Put("s", MillerValue.FromString("x y"));
        using StringWriter output = new();

        writer.WriteRecord(record, output);

        Assert.AreEqual("i=32,s=x y\n", output.ToString());
    }

    [TestMethod]
    public void WriteRecord_NullRecord_Throws()
    {
        DkvpRecordWriter writer = new(new RecordWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
    }

    [TestMethod]
    public void WriteRecord_NullOutput_Throws()
    {
        DkvpRecordWriter writer = new(new RecordWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
    }

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_WritesMultiLineJson() =>
        Assert.AreEqual(
            "a=1,m={\n  \"p|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n},r=[1, \"b,c\"],e={},f=[]\n",
            CollectionFields.Write(new DkvpRecordWriter(new RecordWriterOptions())));
}
