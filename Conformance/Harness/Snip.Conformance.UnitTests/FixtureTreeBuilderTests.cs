namespace Snip.Conformance;

[TestClass]
public sealed class FixtureTreeBuilderTests
{
    private static readonly DateTimeOffset OtherTimestamp = new(2020, 6, 7, 8, 9, 10, TimeSpan.FromHours(2));

    [TestMethod]
    public void WriteTo_FilesAndDirectories_CreatesExactlyTheNamesAdded()
    {
        using TemporaryDirectory temporary = new();
        FixtureTreeBuilder builder = new FixtureTreeBuilder().AddDirectory("empty").AddFile("a/b/c.txt", "c").AddFile("d e.txt", "d");

        using FixtureTree tree = builder.WriteTo(temporary.FixturePath);

        string[] names = [.. Directory.EnumerateFileSystemEntries(tree.RootPath, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(tree.RootPath, path).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal)];
        CollectionAssert.AreEqual(new[] { "a", "a/b", "a/b/c.txt", "d e.txt", "empty" }, names);
        Assert.AreEqual(temporary.FixturePath, tree.RootPath);
    }

    [TestMethod]
    public void WriteTo_TextBytesAndSize_WritesExactContents()
    {
        using TemporaryDirectory temporary = new();
        byte[] bytes = [0x00, 0xff, 0x0d, 0x0a];
        FixtureTreeBuilder builder = new FixtureTreeBuilder()
            .AddFile("text", "é\r\n\n")
            .AddFile("bytes", bytes)
            .AddFileOfSize("sized", 5000)
            .AddFileOfSize("none", 0);

        using FixtureTree tree = builder.WriteTo(temporary.FixturePath);

        CollectionAssert.AreEqual(new byte[] { 0xc3, 0xa9, 0x0d, 0x0a, 0x0a }, File.ReadAllBytes(Path.Combine(tree.RootPath, "text")));
        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Path.Combine(tree.RootPath, "bytes")));
        CollectionAssert.AreEqual(Enumerable.Repeat((byte)'x', 5000).ToArray(), File.ReadAllBytes(Path.Combine(tree.RootPath, "sized")));
        Assert.AreEqual(0, new FileInfo(Path.Combine(tree.RootPath, "none")).Length);
    }

    [TestMethod]
    [DataRow("", false)]
    [DataRow("a", false)]
    [DataRow("a/b", true)]
    [DataRow("a/b/given.txt", true)]
    [DataRow("a/b/default.txt", false)]
    public void WriteTo_Timestamps_SetsTheGivenOneOrTheDefault(string path, bool isGiven)
    {
        using TemporaryDirectory temporary = new();
        FixtureTreeBuilder builder = new FixtureTreeBuilder()
            .AddFile("a/b/given.txt", "1", OtherTimestamp)
            .AddFile("a/b/default.txt", "2")
            .AddDirectory("a/b", OtherTimestamp);

        using FixtureTree tree = builder.WriteTo(temporary.FixturePath);

        DateTimeOffset expected = isGiven ? OtherTimestamp : FixtureTreeBuilder.DefaultTimestamp;
        Assert.AreEqual(expected.UtcDateTime, File.GetLastWriteTimeUtc(Path.Combine(tree.RootPath, path)));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void WriteTo_OnWindows_SetsCreationTime()
    {
        using TemporaryDirectory temporary = new();

        using FixtureTree tree = new FixtureTreeBuilder().AddFile("a", "1", OtherTimestamp).WriteTo(temporary.FixturePath);

        Assert.AreEqual(OtherTimestamp.UtcDateTime, File.GetCreationTimeUtc(Path.Combine(tree.RootPath, "a")));
    }

    [TestMethod]
    public void WriteTo_RootExists_ThrowsAndLeavesItAlone()
    {
        using TemporaryDirectory temporary = new();
        string existing = Path.Combine(temporary.RootPath, "existing");
        File.WriteAllText(existing, "kept");

        Assert.ThrowsExactly<IOException>(() => new FixtureTreeBuilder().WriteTo(existing));

        Assert.AreEqual("kept", File.ReadAllText(existing));
    }

    [TestMethod]
    public void WriteTo_FileAndDirectoryShareAName_ThrowsAndDeletesWhatItWrote()
    {
        using TemporaryDirectory temporary = new();
        FixtureTreeBuilder builder = new FixtureTreeBuilder().AddFile("first", "1").AddDirectory("same").AddFile("same", "2");

        // Windows reports an access error here, Linux and macOS an I/O error.
        Assert.Throws<Exception>(() => builder.WriteTo(temporary.FixturePath));

        Assert.IsFalse(Path.Exists(temporary.FixturePath));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("/a")]
    [DataRow("a/")]
    [DataRow("a//b")]
    [DataRow("./a")]
    [DataRow("a/../../b")]
    public void AddFile_PathNotPlainlyInsideTheRoot_Throws(string path)
    {
        Assert.ThrowsExactly<ArgumentException>(() => new FixtureTreeBuilder().AddFile(path, "1"));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"..\a")]
    [DataRow("C:a")]
    public void AddDirectory_WindowsPathOutsideTheRoot_Throws(string path)
    {
        Assert.ThrowsExactly<ArgumentException>(() => new FixtureTreeBuilder().AddDirectory(path));
    }

    [TestMethod]
    public void AddFile_SamePathTwice_Throws()
    {
        FixtureTreeBuilder builder = new FixtureTreeBuilder().AddFile("a", "1");

        Assert.ThrowsExactly<ArgumentException>(() => builder.AddFile("a", "2"));
    }

    [TestMethod]
    public void AddFileOfSize_NegativeSize_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new FixtureTreeBuilder().AddFileOfSize("a", -1));
    }

    [TestMethod]
    public void Dispose_AProgramAddedFiles_DeletesThemAndMayRunTwice()
    {
        using TemporaryDirectory temporary = new();
        FixtureTree tree = new FixtureTreeBuilder().AddFile("a/b", "1").WriteTo(temporary.FixturePath);
        File.WriteAllText(Path.Combine(tree.RootPath, "a", "added"), "2");

        tree.Dispose();
        tree.Dispose();

        Assert.IsFalse(Path.Exists(temporary.FixturePath));
    }
}
