using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Recutils;

/// <summary>Each expected output was measured with mlr 6.24.0 on the same input.</summary>
[TestClass]
public sealed class RecutilsRecordWriterTests
{
    [TestMethod]
    [DataRow("{\"a b\": \"x\\ny\", \"f\": \"\"}\n{}\n{\"a\": 1}\n", "a b: x\n+ y\nf: \n\n\na: 1\n\n")]
    [DataRow("", "")]
    public void WriteRecord_Records_WritesALineForEachFieldAndAnEmptyOne(string json, string expected) =>
        Assert.AreEqual(expected, MillerFlagFormats.Cat(json, "--ijson", "--orecutils"));

    [TestMethod]
    public void WriteRecord_NullArguments_Throw()
    {
        RecutilsRecordWriter writer = new(new RecordWriterOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new Records.MillerMap(), null!));
    }
}
