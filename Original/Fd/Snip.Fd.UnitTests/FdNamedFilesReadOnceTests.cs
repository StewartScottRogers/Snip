using Snip.Ignore;

namespace Snip.Fd;

[TestClass]
public sealed class FdNamedFilesReadOnceTests
{
    [TestMethod]
    public void ReadNamedFile_AskedTwice_ReadsOnce()
    {
        CountingFiles files = new();
        FdNamedFilesReadOnce once = new(files);

        byte[]? first = once.ReadNamedFile("pipe");

        Assert.AreSame(first, once.ReadNamedFile("pipe"));
        Assert.AreEqual(1, files.NamedReads);
    }

    [TestMethod]
    public void ReadNamedFile_ThatFailed_FailsAgainWithoutReading()
    {
        CountingFiles files = new() { Fails = true };
        FdNamedFilesReadOnce once = new(files);

        Assert.ThrowsExactly<IOException>(() => once.ReadNamedFile("device"));
        Assert.ThrowsExactly<IOException>(() => once.ReadNamedFile("device"));
        Assert.AreEqual(1, files.NamedReads);
    }

    [TestMethod]
    public void EveryOtherQuestion_GoesToTheFiles()
    {
        CountingFiles files = new();
        FdNamedFilesReadOnce once = new(files);

        Assert.IsTrue(once.Exists("x"));
        Assert.IsNull(once.ReadFile("x"));
        Assert.AreEqual("real x", once.FindRealPath("x"));
    }

    private sealed class CountingFiles : IIgnoreFileSystem
    {
        public int NamedReads { get; private set; }

        public bool Fails { get; init; }

        public bool Exists(string path) => true;

        public byte[]? ReadFile(string path) => null;

        public byte[]? ReadNamedFile(string path)
        {
            NamedReads++;
            return Fails ? throw new IOException("no end") : [1];
        }

        public string? FindRealPath(string path) => "real " + path;
    }
}
