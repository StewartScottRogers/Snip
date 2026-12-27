using System.Text;

namespace Snip.StandardStreams;

/// <summary>What becomes of a byte of a name that is not UTF-8, held as U+DC80 to U+DCFF, for each kind of writer (ADR-0454).</summary>
[TestClass]
public sealed class PathBytesOutputTests
{
    // Not data rows: an attribute cannot hold half of a pair. "bad" + FF, a real U+FFFD, and an emoji whose second half is in the same range.
    private const string Name = "bad\uDCFF \uFFFD \U0001F480\n";

    private static readonly byte[] NameBytes = [.. "bad"u8, 0xFF, .. " \uFFFD \U0001F480\n"u8];

    [TestMethod]
    public void Write_StreamOfTheProcess_GetsTheBytesInTheOrderOfTheWrites()
    {
        FakeDescriptor descriptor = new("first ".Length, NameBytes.Length, "last".Length);
        using StreamWriter writer = new(new DescriptorStream(descriptor, FileAccess.Write), new UTF8Encoding(false));

        writer.Write("first ");
        PathBytesOutput.Write(writer, Name, isWindows: false, ProcessStandardStreams.FindStreamOf);
        PathBytesOutput.Write(writer, "last", isWindows: false, ProcessStandardStreams.FindStreamOf);
        writer.Flush();

        CollectionAssert.AreEqual((byte[])[.. "first "u8, .. NameBytes, .. "last"u8], descriptor.Written);
    }

    [TestMethod]
    public void Write_WriterOfTheCallersOwn_GetsValidText()
    {
        using StringWriter writer = new();

        PathBytesOutput.Write(writer, Name, isWindows: false, ProcessStandardStreams.FindStreamOf);

        Assert.AreEqual("bad\uFFFD \uFFFD \U0001F480\n", writer.ToString());
    }

    [TestMethod]
    public void Write_TextWithoutSuchAByte_NeverLooksForAStream()
    {
        using StringWriter writer = new();

        PathBytesOutput.Write(writer, "é \uFFFD", isWindows: false, _ => throw new AssertFailedException("Asked for a stream."));

        Assert.AreEqual("é \uFFFD", writer.ToString());
    }

    [TestMethod]
    public void Write_OnWindows_LeavesHalfASurrogatePairAsItIs()
    {
        using StringWriter writer = new();

        PathBytesOutput.Write(writer, Name, isWindows: true, _ => throw new AssertFailedException("Asked for a stream."));

        Assert.AreEqual(Name, writer.ToString());
    }

    [TestMethod]
    public void Write_OnThisPlatform_WritesOrdinaryText()
    {
        using StringWriter writer = new();

        PathBytesOutput.Write(writer, "a\n");

        Assert.AreEqual("a\n", writer.ToString());
    }

    [TestMethod]
    public void Write_ReaderOfTheOutputHasGone_Throws()
    {
        FakeDescriptor descriptor = new() { ReaderGoesAfterCounts = true };
        using StreamWriter writer = new(new DescriptorStream(descriptor, FileAccess.Write, reportsGoneReader: true));

        Assert.ThrowsExactly<OutputReaderGoneException>(() => PathBytesOutput.Write(writer, Name, isWindows: false, ProcessStandardStreams.FindStreamOf));
    }

    [TestMethod]
    public void TakesBytes_OnlyForAWriterOverAStreamOfTheProcess()
    {
        using StreamWriter ofTheProcess = new(new DescriptorStream(new FakeDescriptor(), FileAccess.Write));
        using StringWriter callers = new();

        Assert.IsTrue(PathBytesOutput.TakesBytes(ofTheProcess));
        Assert.IsFalse(PathBytesOutput.TakesBytes(callers));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathBytesOutput.TakesBytes(null!));
    }

    [TestMethod]
    public void Write_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => PathBytesOutput.Write(null!, "a"));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathBytesOutput.Write(TextWriter.Null, null!));
    }
}
