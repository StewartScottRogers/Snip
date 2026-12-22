using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ijsonl --ocsvlite [flags] cat</c>.</summary>
[TestClass]
public sealed class CsvLiteRecordWriterTests
{
    [TestMethod]
    public void WriteRecord_SchemaChanges_StartsANewBlockForEach()
    {
        string written = CsvWriterFixture.Write(new CsvLiteRecordWriter(new RecordWriterOptions(), new CsvWriterOptions()), CsvWriterFixture.SchemaChanges);

        Assert.AreEqual("a,b\n1,2\n\nb,a\n3,4\n\nx,y\n5,6\n\nx,y,z\n7,8,9\n\nx\n1\n\ns,t,u,v,w,k y\n lead,q\"x,l\nf,c\rr,,tab\tx\n", written);
    }

    [TestMethod]
    public void WriteRecord_Headerless_KeepsTheEmptyLinesBetweenBlocks()
    {
        string written = CsvWriterFixture.Write(new CsvLiteRecordWriter(new RecordWriterOptions(), new CsvWriterOptions { HeaderlessOutput = true }), CsvWriterFixture.SchemaChanges);

        Assert.AreEqual("1,2\n\n3,4\n\n5,6\n\n7,8,9\n\n1\n\n lead,q\"x,l\nf,c\rr,,tab\tx\n", written);
    }

    [TestMethod]
    public void WriteRecord_Separators_WritesWithThem()
    {
        CsvLiteRecordWriter writer = new(new RecordWriterOptions { FieldSeparator = "::", RecordSeparator = ";" }, new CsvWriterOptions());

        string written = CsvWriterFixture.Write(writer, CsvWriterFixture.SchemaChanges);

        Assert.AreEqual("a::b;1::2;;b::a;3::4;;x::y;5::6;;x::y::z;7::8::9;;x;1;;s::t::u::v::w::k y; lead::q\"x::l\nf::c\rr::::tab\tx;", written);
    }

    [TestMethod]
    public void WriteRecord_QuoteAll_DoesNotQuote()
    {
        string written = CsvWriterFixture.Write(new CsvLiteRecordWriter(new RecordWriterOptions(), new CsvWriterOptions { QuoteAll = true }), CsvWriterFixture.Quoting);

        Assert.AreEqual("s,t,u,v,w,k y,n\n lead,q\"x,l\nf,c\rr,,tab\tx,1\n", written);
    }

    [TestMethod]
    [DataRow("{\"a\":1,\"b\":2}\n{\"a\":3}\n{\"a\":4,\"b\":5,\"c\":6}\n", "a,b\n1,2\n\na\n3\n\na,b,c\n4,5,6\n")]
    [DataRow("{\"a\":1}\n{}\n{\"b\":2}\n", "a\n1\n\nb\n2\n")]
    [DataRow("{}\n{\"a\":1}\n", "\na\n1\n")]
    [DataRow("{\"a\":1}\n{}\n{}\n{\"a\":2}\n", "a\n1\n\na\n2\n")]
    public void WriteRecord_EmptyRecordsAndLengthChanges_StartNewBlocks(string input, string expected)
    {
        Assert.AreEqual(expected, CsvWriterFixture.Write(new CsvLiteRecordWriter(new RecordWriterOptions(), new CsvWriterOptions()), input));
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        CsvLiteRecordWriter writer = new(new RecordWriterOptions(), new CsvWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => new CsvLiteRecordWriter(new RecordWriterOptions(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
    }

    [TestMethod]
    public void EndOfStream_WritesNothing()
    {
        CsvLiteRecordWriter writer = new(new RecordWriterOptions(), new CsvWriterOptions());
        using StringWriter output = new();

        writer.EndOfStream(output);

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void WriteRecord_MapAndArrayFields_WritesUnquotedMultiLineJson() =>
        Assert.AreEqual(
            "a,m,r,e,f\n1,{\n  \"p|q\": \"│\",\n  \"y\": [\n    1,\n    {\n      \"z\": 31\n    }\n  ]\n},[1, \"b,c\"],{},[]\n",
            CollectionFields.Write(new CsvLiteRecordWriter(new RecordWriterOptions(), new CsvWriterOptions())));
}
