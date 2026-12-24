namespace Snip.Gdu.Scanner;

/// <summary>
/// Changes to a tree, pinned to what gdu 6.0.0 exports (E) after the same change in its terminal UI on Windows, on
/// <see cref="Scanned"/>'s tree on disk and on <see cref="WithHardLinks"/>'s tree read from an export with inodes.
/// A test that is not measured says so.
/// </summary>
[TestClass]
public sealed class DiskDirectoryTests
{
    private const long Old = 1588636800;
    private const long Late = 1704067200;

    [TestMethod]
    public void Device_IsItsEntrysAndZeroWhenThatIsNotKnown()
    {
        ScanEntry entry = new("d", "/d", ScanEntryKind.Directory, 0, 0, DateTimeOffset.UnixEpoch);

        Assert.AreEqual((ulong.MaxValue, 0UL), (new DiskDirectory("d", entry with { Device = ulong.MaxValue }).Device, new DiskDirectory("d", entry).Device));
    }

    [TestMethod]
    public void Remove_OnlyFileOfANestedDirectory_LowersEveryAncestorAndKeepsTheirTimes()
    {
        DiskDirectory top = Scanned();
        DiskDirectory sub = Below(top, "a", "sub");
        DiskItem removed = sub.Children[0];

        sub.Remove(removed);

        AssertTree(
            top,
            $" w asize=2107 dsize=2107 items=10 mtime={Late}",
            $"  a asize=100 dsize=100 items=3 mtime={Late}",
            $"   one asize=100 dsize=100 items=1 mtime={Old}",
            $"   sub asize=0 dsize=0 items=1 mtime={Late}",
            $"  e asize=7 dsize=7 items=2 mtime={Old}",
            $"   only asize=7 dsize=7 items=1 mtime={Old}",
            $"  l1 asize=1000 dsize=1000 items=2 mtime={Old}",
            $"   f asize=1000 dsize=1000 items=1 mtime={Old}",
            $"  l2 asize=1000 dsize=1000 items=2 mtime={Old}",
            $"   g asize=1000 dsize=1000 items=1 mtime={Old}");
        Assert.IsNull(removed.Parent);
    }

    [TestMethod]
    public void Remove_Directory_TakesEverythingBelowItOutOfEveryAncestor()
    {
        DiskDirectory top = Scanned();
        DiskDirectory a = Below(top, "a");

        a.Remove(Below(a, "sub"));

        AssertUnflaggedTotals(top, 2107, 2107, 9, Late);
        AssertUnflaggedTotals(a, 100, 100, 2, Late);
        Assert.HasCount(1, a.Children);
    }

    [TestMethod]
    public void Remove_UnreadableDirectory_LeavesTheAncestorsFlagged()
    {
        // From gdu's source, not measured: RemoveFile changes no flag.
        DiskDirectory top = NewDirectory("w", "/w");
        DiskDirectory locked = NewDirectory("locked", "/w/locked");
        top.Add(locked);
        locked.MarkUnreadable("denied");
        DiskUsageTotals.Compute(top, filteringFiles: false);

        top.Remove(locked);

        Assert.AreEqual(DiskItemFlag.ErrorBelow, top.Flag);
        Assert.AreEqual(1, top.ItemCount);
    }

    [TestMethod]
    public void Remove_CountedHardLink_CountsTheOtherLinkInstead()
    {
        DiskDirectory top = WithHardLinks();
        DiskDirectory l1 = Below(top, "l1");

        l1.Remove(l1.Children[0]);

        AssertTree(
            top,
            $" w asize=1107 dsize=4203 items=8 mtime={Old}",
            $"  a asize=100 dsize=100 items=2 mtime={Old}",
            $"   one asize=100 dsize=100 items=1 mtime={Old}",
            $"  e asize=7 dsize=7 items=2 mtime={Old}",
            $"   only asize=7 dsize=7 items=1 mtime={Old}",
            $"  l1 asize=0 dsize=0 items=1 mtime={Old}",
            $"  l2 asize=1000 dsize=4096 items=2 mtime={Old}",
            $"  Hg asize=1000 dsize=4096 items=1 mtime={Old}");
    }

    [TestMethod]
    public void Remove_UncountedHardLink_TakesNoSizeWithIt()
    {
        DiskDirectory top = WithHardLinks();
        DiskDirectory l2 = Below(top, "l2");

        l2.Remove(l2.Children[0]);

        AssertUnflaggedTotals(top, 1107, 4203, 8, Old);
        AssertUnflaggedTotals(Below(top, "l1"), 1000, 4096, 2, Old);
        AssertUnflaggedTotals(l2, 0, 0, 1, Old);
    }

    [TestMethod]
    public void Remove_DirectoryWithTheCountedHardLink_CountsTheOtherLinkInstead()
    {
        DiskDirectory top = WithHardLinks();

        top.Remove(Below(top, "l1"));

        AssertUnflaggedTotals(top, 1107, 4203, 7, Old);
        AssertUnflaggedTotals(Below(top, "l2"), 1000, 4096, 2, Old);
    }

    [TestMethod]
    public void Remove_BothHardLinksInTurn_TakesTheSizeWithTheLast()
    {
        // From gdu's source, not measured.
        DiskDirectory top = WithHardLinks();
        DiskDirectory l2 = Below(top, "l2");
        top.Remove(Below(top, "l1"));

        l2.Remove(l2.Children[0]);

        AssertUnflaggedTotals(top, 107, 107, 6, Old);
        AssertUnflaggedTotals(l2, 0, 0, 1, Old);
    }

    [TestMethod]
    public void Remove_ItemOfAnotherDirectory_ThrowsAndChangesNothing()
    {
        DiskDirectory top = Scanned();
        string before = ScanTreeText.Describe(top);

        Assert.ThrowsExactly<ArgumentException>(() => top.Remove(Below(top, "a", "sub")));

        Assert.AreEqual(before, ScanTreeText.Describe(top));
    }

    [TestMethod]
    public void ReplaceWithEmptyFile_File_KeepsItCountedWithNoSizeOrTime()
    {
        DiskDirectory top = Scanned();
        DiskDirectory sub = Below(top, "a", "sub");

        DiskFile empty = sub.ReplaceWithEmptyFile((DiskFile)sub.Children[0]);

        AssertUnflaggedTotals(top, 2107, 2107, 11, Late);
        AssertUnflaggedTotals(Below(top, "a"), 100, 100, 4, Late);
        AssertUnflaggedTotals(sub, 0, 0, 2, Late);
        Assert.AreSame(empty, sub.Children[0]);
        Assert.AreSame(sub, empty.Parent);
        Assert.AreEqual("new", empty.Name);
        Assert.AreEqual("/w/a/sub/new", empty.FullPath);
        Assert.AreEqual(DateTimeOffset.MinValue, empty.ModificationTime);
        Assert.IsTrue(empty.IsRegular);
    }

    [TestMethod]
    public void ReplaceWithEmptyFile_CountedHardLink_CountsTheOtherLinkAndKeepsTheFlag()
    {
        DiskDirectory top = WithHardLinks();
        DiskDirectory l1 = Below(top, "l1");

        DiskFile empty = l1.ReplaceWithEmptyFile((DiskFile)l1.Children[0]);

        AssertUnflaggedTotals(top, 1107, 4203, 9, Old);
        AssertUnflaggedTotals(l1, 0, 0, 2, Old);
        AssertUnflaggedTotals(Below(top, "l2"), 1000, 4096, 2, Old);
        Assert.AreEqual(DiskItemFlag.HardLink, empty.Flag);
        Assert.IsNull(empty.Inode);
        Assert.IsFalse(empty.IsHardLinked);
    }

    [TestMethod]
    public void ReplaceWithEmptyFile_NotRegularFile_StaysNotRegular()
    {
        // Not measured: gdu refuses to empty such a file before it changes the tree.
        DiskDirectory top = NewDirectory("w", "/w");
        top.Add(new DiskFile("pipe", new ScanEntry("pipe", "/w/pipe", ScanEntryKind.Other, 3, 3, At(Old))));

        DiskFile empty = top.ReplaceWithEmptyFile((DiskFile)top.Children[0]);

        Assert.IsFalse(empty.IsRegular);
        Assert.AreEqual(DiskItemFlag.NotRegular, empty.Flag);
    }

    [TestMethod]
    public void ReplaceWithNewScan_ChangedDirectory_AddsTheTreeUpAgainAndKeepsTheTopsLaterTime()
    {
        DiskDirectory top = Scanned();
        DiskDirectory old = Below(top, "a");
        DiskDirectory scanned = NewDirectory("/w/a", "/w/a");
        AddFile(scanned, "added", 11, 11);
        AddFile(scanned, "one", 100, 100);
        AddDirectory(scanned, "sub");
        DiskUsageTotals.Compute(scanned, filteringFiles: false);

        top.ReplaceWithNewScan(old, scanned, filteringFiles: false);

        AssertTree(
            top,
            $" w asize=2630 dsize=2118 items=11 mtime={Late}",
            $"  a asize=623 dsize=111 items=4 mtime={Old}",
            $"   added asize=11 dsize=11 items=1 mtime={Old}",
            $"   one asize=100 dsize=100 items=1 mtime={Old}",
            $"   sub asize=512 dsize=0 items=1 mtime={Old}",
            $"  e asize=7 dsize=7 items=2 mtime={Old}",
            $"   only asize=7 dsize=7 items=1 mtime={Old}",
            $"  l1 asize=1000 dsize=1000 items=2 mtime={Old}",
            $"   f asize=1000 dsize=1000 items=1 mtime={Old}",
            $"  l2 asize=1000 dsize=1000 items=2 mtime={Old}",
            $"   g asize=1000 dsize=1000 items=1 mtime={Old}");
        Assert.AreSame(top, scanned.Parent);
        Assert.IsNull(old.Parent);
    }

    [TestMethod]
    public void ReplaceWithNewScan_DirectoryWithTheCountedLinkNowUnlinked_CountsBothFiles()
    {
        DiskDirectory top = WithHardLinks();
        DiskDirectory scanned = NewDirectory("/w/l1", "/w/l1");
        AddFile(scanned, "f", 1000, 1000);
        DiskUsageTotals.Compute(scanned, filteringFiles: false);

        top.ReplaceWithNewScan(Below(top, "l1"), scanned, filteringFiles: false);

        AssertUnflaggedTotals(top, 2107, 5203, 9, Old);
        AssertUnflaggedTotals(Below(top, "l1"), 1000, 1000, 2, Old);
        AssertUnflaggedTotals(Below(top, "l2"), 1000, 4096, 2, Old);
    }

    [TestMethod]
    public void ReplaceWithNewScan_DirectoryWithTheCountedLinkStillLinked_CountsItOnceInTheSamePlace()
    {
        // From gdu's source, not measured: Windows gives gdu no inodes.
        DiskDirectory top = WithHardLinks();
        DiskDirectory scanned = NewDirectory("/w/l1", "/w/l1");
        AddFile(scanned, "f", 1000, 4096, inode: 5);
        DiskUsageTotals.Compute(scanned, filteringFiles: false);

        top.ReplaceWithNewScan(Below(top, "l1"), scanned, filteringFiles: false);

        AssertUnflaggedTotals(top, 1107, 4203, 9, Old);
        AssertUnflaggedTotals(Below(top, "l1"), 1000, 4096, 2, Old);
        AssertUnflaggedTotals(Below(top, "l2"), 0, 0, 2, Old);
    }

    [TestMethod]
    public void ReplaceWithNewScan_NowUnreadable_FlagsEveryAncestorAndKeepsTheFlagOnceReadAgain()
    {
        // From gdu's source, not measured.
        DiskDirectory top = Scanned();
        DiskDirectory a = Below(top, "a");
        DiskDirectory locked = NewDirectory("/w/a/sub", "/w/a/sub");
        locked.MarkUnreadable("denied");

        a.ReplaceWithNewScan(Below(a, "sub"), locked, filteringFiles: false);
        string flagsWhenUnreadable = $"{top.Flag}{a.Flag}{Below(a, "sub").Flag}";
        a.ReplaceWithNewScan(locked, NewDirectory("/w/a/sub", "/w/a/sub"), filteringFiles: false);

        Assert.AreEqual("..!", flagsWhenUnreadable);
        Assert.AreEqual(".. ", $"{top.Flag}{a.Flag}{Below(a, "sub").Flag}");
    }

    [TestMethod]
    public void ReplaceWithNewScan_DirectoryBesideOneThatKeepsItsExportedTotals_LeavesThoseAsTheyWere()
    {
        // From gdu's source, not measured: statsFromJSON.
        DiskDirectory top = NewDirectory("w", "/w");
        DiskDirectory kept = AddDirectory(top, "kept");
        kept.KeepsTotals = true;
        (kept.ApparentSize, kept.DiskUsage, kept.ItemCount) = (70, 80, 9);
        DiskDirectory old = AddDirectory(top, "old");
        DiskDirectory scanned = NewDirectory("/w/old", "/w/old");
        AddFile(scanned, "f", 3, 4);

        top.ReplaceWithNewScan(old, scanned, filteringFiles: false);

        AssertUnflaggedTotals(kept, 70, 80, 9, Old);
        AssertUnflaggedTotals(top, 73, 84, 12, Old);
    }

    // w: a (one, sub/new), e (only), l1 (f), l2 (g); the only late time is new's.
    private static DiskDirectory Scanned()
    {
        DiskDirectory top = NewDirectory("w", "/w");
        DiskDirectory a = AddDirectory(top, "a");
        AddFile(a, "one", 100, 100);
        AddFile(AddDirectory(a, "sub"), "new", 50, 50, modified: Late);
        AddFile(AddDirectory(top, "e"), "only", 7, 7);
        AddFile(AddDirectory(top, "l1"), "f", 1000, 1000);
        AddFile(AddDirectory(top, "l2"), "g", 1000, 1000);
        DiskUsageTotals.Compute(top, filteringFiles: false);
        return top;
    }

    // w: a (one), e (only), and l1/f and l2/g, two links to one file.
    private static DiskDirectory WithHardLinks()
    {
        DiskDirectory top = NewDirectory("w", "/w");
        AddFile(AddDirectory(top, "a"), "one", 100, 100);
        AddFile(AddDirectory(top, "e"), "only", 7, 7);
        AddFile(AddDirectory(top, "l1"), "f", 1000, 4096, inode: 5);
        AddFile(AddDirectory(top, "l2"), "g", 1000, 4096, inode: 5);
        DiskUsageTotals.Compute(top, filteringFiles: false);
        return top;
    }

    private static DiskDirectory NewDirectory(string name, string path) => new(name, new ScanEntry(name, path, ScanEntryKind.Directory, 0, 0, At(Old)));

    private static DiskDirectory AddDirectory(DiskDirectory parent, string name)
    {
        DiskDirectory directory = NewDirectory(name, $"{parent.FullPath}/{name}");
        parent.Add(directory);
        return directory;
    }

    private static void AddFile(DiskDirectory parent, string name, long size, long usage, ulong? inode = null, long modified = Old) =>
        parent.Add(new DiskFile(name, new ScanEntry(name, $"{parent.FullPath}/{name}", ScanEntryKind.RegularFile, size, usage, At(modified)) { Device = 1, Inode = inode, LinkCount = inode is null ? 1 : 2 }));

    private static DateTimeOffset At(long seconds) => DateTimeOffset.FromUnixTimeSeconds(seconds);

    private static DiskDirectory Below(DiskDirectory top, params string[] names) =>
        names.Aggregate(top, (directory, name) => (DiskDirectory)directory.Children.Single(child => child.Name == name));

    private static void AssertTree(DiskDirectory top, params string[] lines) => Assert.AreEqual(string.Join('\n', lines), ScanTreeText.Describe(top));

    private static void AssertUnflaggedTotals(DiskDirectory directory, long apparentSize, long diskUsage, long itemCount, long modified) =>
        Assert.AreEqual((DiskItemFlag.None, apparentSize, diskUsage, itemCount, At(modified)), (directory.Flag, directory.ApparentSize, directory.DiskUsage, directory.ItemCount, directory.ModificationTime));
}
