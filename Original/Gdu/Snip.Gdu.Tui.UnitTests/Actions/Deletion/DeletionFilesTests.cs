using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>This machine's disk, in a temporary directory.</summary>
[TestClass]
public sealed class DeletionFilesTests
{
    private readonly TemporaryDeletionTree tree = new();
    private readonly IDeletionFiles files = DeletionFiles.ForThisMachine();

    [TestCleanup]
    public void DeleteTree() => tree.Dispose();

    [TestMethod]
    public void KindOf_EachEntry_DoesNotFollowLinks()
    {
        Assert.AreEqual(DiskEntryKind.File, files.KindOf(tree.PathOf("in", "file")));
        Assert.AreEqual(DiskEntryKind.Directory, files.KindOf(tree.PathOf("in", "sub")));
        Assert.AreEqual(DiskEntryKind.Link, files.KindOf(tree.PathOf("in", "filelink")));
        Assert.AreEqual(DiskEntryKind.Link, files.KindOf(tree.PathOf("in", "dirlink")));
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf(tree.PathOf("in", "none")));
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf(tree.PathOf("none", "none")));
        Assert.AreEqual(Path.DirectorySeparatorChar, files.DirectorySeparator);
        Assert.AreEqual(OperatingSystem.IsWindows(), files.IsWindows);
    }

    [TestMethod]
    public void ListNames_Directory_GivesEveryName()
    {
        IReadOnlyList<string> names = files.ListNames(tree.PathOf("in"), out string? failure);
        IReadOnlyList<string> none = files.ListNames(tree.PathOf("none"), out string? missing);

        Assert.IsNull(failure);
        Assert.AreSequenceEqual(["dirlink", "file", "filelink", "sub"], names.Order(StringComparer.Ordinal));
        Assert.IsEmpty(none);
        Assert.AreEqual(OperatingSystem.IsWindows() ? "The system cannot find the path specified." : "no such file or directory", missing);
    }

    [TestMethod]
    public void DeleteEntry_Links_LeavesWhatTheyPointAt()
    {
        Assert.IsNull(files.DeleteEntry(tree.PathOf("in", "filelink"), isDirectory: false));
        Assert.IsNull(files.DeleteEntry(tree.PathOf("in", "dirlink"), isDirectory: false));

        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf(tree.PathOf("in", "filelink")));
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf(tree.PathOf("in", "dirlink")));
        Assert.AreEqual("precious", File.ReadAllText(tree.Precious));
    }

    [TestMethod]
    public void DeleteEntry_DirectoryWithEntries_SaysItIsNotEmpty()
    {
        string? failure = files.DeleteEntry(tree.PathOf("in", "sub"), isDirectory: true);

        Assert.AreEqual(OperatingSystem.IsWindows() ? "The directory is not empty." : "directory not empty", failure);
        Assert.IsTrue(File.Exists(tree.PathOf("in", "sub", "deep")));
    }

    [TestMethod]
    public void DeleteEntry_FileThenAgain_SucceedsBothTimes()
    {
        Assert.IsNull(files.DeleteEntry(tree.PathOf("in", "file"), isDirectory: false));
        Assert.IsNull(files.DeleteEntry(tree.PathOf("in", "file"), isDirectory: false));
        Assert.IsNull(files.DeleteEntry(tree.PathOf("none", "file"), isDirectory: true));

        Assert.IsFalse(File.Exists(tree.PathOf("in", "file")));
    }

    [TestMethod]
    public void Truncate_File_LeavesItWithNoBytes()
    {
        Assert.IsNull(files.LookAt(tree.PathOf("in", "file")));
        Assert.IsNull(files.Truncate(tree.PathOf("in", "file")));

        Assert.AreEqual(0, new FileInfo(tree.PathOf("in", "file")).Length);
    }

    [TestMethod]
    public void Delete_ScannedDirectoryWithLinks_LeavesWhatTheyPointAt()
    {
        DiskDirectory root = (DiskDirectory)new DirectoryScanner(new SystemScanFileSystem(), IncludeEverythingScanFilter.Instance, new ScanOptions())
            .ScanAsync([tree.PathOf()], CancellationToken.None).GetAwaiter().GetResult().Root!;
        DiskItem item = root.Children.Single(child => child.Name == "in");

        DeletionOutcome outcome = new ItemDeleter(files, inParallel: false).Prepare(item, DeletionMode.Delete)();

        Assert.IsNull(outcome.Failure);
        Assert.IsFalse(Directory.Exists(tree.PathOf("in")));
        Assert.AreEqual("precious", File.ReadAllText(tree.Precious));
    }
}
