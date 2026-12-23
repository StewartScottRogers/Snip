using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

[TestClass]
public sealed class ViewedTextTests
{
    [TestMethod]
    [DataRow("")]
    [DataRow("a")]
    [DataRow("plain text\nof two lines")]
    [DataRow("BZ is no bzip2 file")]
    public void Of_AnyOtherFile_IsTheFile(string content) => Assert.AreEqual(content, CompressedSamples.ReadAll(Encoding.UTF8.GetBytes(content)));

    [TestMethod]
    public void Of_CompressedFiles_IsWhatTheyHold()
    {
        Assert.AreEqual("one\n", CompressedSamples.ReadAll(CompressedSamples.Gzip("one\n")));
        Assert.AreEqual("hello\nworld\n", CompressedSamples.ReadAll(CompressedSamples.Bzip2));
        Assert.AreEqual("one\ntwo\n", CompressedSamples.ReadAll(CompressedSamples.Xz));
    }

    [TestMethod]
    public void Of_AFileThatCannotBeRead_SaysThatItIsTheHeader()
    {
        using InterruptibleStream file = new(new FakeViewedFiles.ClosingStream([]) { Failure = new IOException("bad disk") }, () => false, failure => failure.Message);

        ViewedFileException failure = Assert.ThrowsExactly<ViewedFileException>(() => ViewedText.Of(file));

        Assert.AreEqual("error reading file header: bad disk", failure.Message);
    }
}
