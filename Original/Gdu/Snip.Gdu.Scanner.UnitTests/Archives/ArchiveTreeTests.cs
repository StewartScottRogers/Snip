namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class ArchiveTreeTests
{
    private static readonly DateTimeOffset ArchiveModified = new(2021, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Finish_ArchiveCountsAsTheFileItIs_AndItsDirectoriesAsWhatTheyHold()
    {
        ArchiveTree tree = NewTree();
        tree.AddFile(["d", "e", "f"], 100, 10, ArchiveBytes.Modified);
        tree.AddFile(["d", "g"], 5, 6, ArchiveModified.AddDays(1));
        tree.EnsureDirectory(["empty"]);

        DiskDirectory archive = tree.Finish();

        Assert.AreEqual((50L, 60L, 6L, ArchiveModified), (archive.ApparentSize, archive.DiskUsage, archive.ItemCount, archive.ModificationTime));
        Assert.AreEqual(ArchiveTree.ZipFlag, archive.Flag);
        DiskDirectory directory = (DiskDirectory)archive.Children[0];
        Assert.AreEqual((105L, 16L, 4L, ArchiveModified.AddDays(1)), (directory.ApparentSize, directory.DiskUsage, directory.ItemCount, directory.ModificationTime));
        Assert.AreEqual(ArchiveTree.ZipFlag, directory.Flag);
        Assert.AreEqual(DiskDirectory.EmptyDirectoryApparentSize, archive.Children[1].ApparentSize);
        DiskUsageTotals.Compute(archive, filteringFiles: false);
        Assert.AreEqual(50, archive.ApparentSize);
    }

    [TestMethod]
    public void FullPath_InsideTheArchive_IsJoinedAsGduJoinsIt()
    {
        ArchiveTree tree = NewTree();
        tree.AddFile(["d", "f"], 1, 1, ArchiveBytes.Modified);

        DiskDirectory directory = (DiskDirectory)tree.Finish().Children[0];

        Assert.AreEqual("C:\\t\\a.zip\\d", directory.FullPath);
        Assert.AreEqual("C:\\t\\a.zip/d/f", directory.Children[0].FullPath);
    }

    [TestMethod]
    public void EnsureDirectory_KnownOne_IsGivenAgain()
    {
        ArchiveTree tree = NewTree();
        DiskDirectory inner = tree.EnsureDirectory(["a", "b"]);

        Assert.AreSame(inner, tree.EnsureDirectory(["a", "b"]));
        Assert.AreSame(inner.Parent, tree.EnsureDirectory(["a"]));
        Assert.AreSame(inner.Parent!.Parent, tree.EnsureDirectory([]));
        Assert.AreSame(inner.Parent, tree.EnsureDirectory(["a", "c"]).Parent);
    }

    [TestMethod]
    public void AddFile_NegativeSizesOrATotalOver64Bits_AreRefused()
    {
        AssertRefused(tree => tree.AddFile(["f"], -1, 0, default));
        AssertRefused(tree => tree.AddFile(["f"], 0, -1, default));
        AssertRefused(tree => tree.AddFile(["f"], 1, 0, default), tree => tree.AddFile(["g"], long.MaxValue, 0, default));
        AssertRefused(tree => tree.AddFile(["f"], 0, 1, default), tree => tree.AddFile(["g"], 0, long.MaxValue, default));
    }

    [TestMethod]
    public void Limits_EachIsKept()
    {
        AssertRefused(tree => tree.CountEntry(), tree => tree.CountEntry(), tree => tree.CountEntry());
        AssertRefused(tree => tree.EnsureDirectory(["1", "2", "3"]), tree => tree.EnsureDirectory(["1", "2", "3", "4"]));
        AssertRefused(tree => tree.AddFile([new string('n', 1000)], 1, 1, default));
        AssertRefused(tree => tree.EnsureDirectory([new string('n', 1000)]));
    }

    // Every step but the last is taken.
    private static void AssertRefused(params Action<ArchiveTree>[] steps)
    {
        ArchiveTree tree = NewTree(new ArchiveLimits { Entries = 2, Levels = 3, PathCharacters = 1000 });
        foreach (Action<ArchiveTree> step in steps[..^1])
        {
            step(tree);
        }

        Assert.ThrowsExactly<UnreadableArchiveException>(() => steps[^1](tree));
    }

    private static ArchiveTree NewTree(ArchiveLimits? limits = null)
    {
        DiskFile archive = new("a.zip", new ScanEntry("a.zip", "C:\\t\\a.zip", ScanEntryKind.RegularFile, 50, 60, ArchiveModified));
        return new ArchiveTree(archive, ArchiveTree.ZipFlag, '\\', limits ?? new ArchiveLimits());
    }
}
