using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>Items as a database keeps them, compared with the disk of <see cref="FixtureTree"/>.</summary>
[TestClass]
public sealed class StoredItemCheckTests
{
    private readonly FixtureTree disk = new();

    [TestMethod]
    [DataRow("a")]
    [DataRow("a/b")]
    [DataRow("big.bin")]
    [DataRow("link")]
    [DataRow("empty")]
    public void FindChange_NothingChanged_IsNone(string item) => Assert.IsNull(Find(item));

    [TestMethod]
    [DataRow("a")]
    [DataRow("a/b/two.json")]
    [DataRow("big.bin")]
    public void FindChange_ItemGoneAlready_IsNone(string item)
    {
        DiskItem stored = Stored(item);
        disk.Remove("/work/t/" + item);

        Assert.IsNull(new StoredItemCheck(disk).FindChange(stored));
    }

    [TestMethod]
    public void FindChange_DirectoryAndTheOneAboveAreGone_IsNone()
    {
        DiskItem stored = Stored("a/b/two.json");
        disk.Remove("/work/t/a");

        Assert.IsNull(new StoredItemCheck(disk).FindChange(stored));
    }

    [TestMethod]
    [DataRow("big.bin", ScanEntryKind.Directory, 0)]
    [DataRow("a", ScanEntryKind.RegularFile, 6000)]
    [DataRow("a", ScanEntryKind.SymbolicLink, 0)]
    [DataRow("big.bin", ScanEntryKind.SymbolicLink, 70000)]
    [DataRow("link", ScanEntryKind.RegularFile, 9)]
    [DataRow("big.bin", ScanEntryKind.RegularFile, 70001)]
    public void FindChange_AnotherKindOrSize_Refuses(string item, ScanEntryKind kind, long size) =>
        AssertChanged(item, () =>
        {
            disk.Remove("/work/t/" + item);
            disk.Add("/work/t/" + item, kind, size);
        });

    [TestMethod]
    [DataRow("big.bin")]
    [DataRow("a")]
    public void FindChange_FileWithAnotherTime_Refuses(string item) =>
        AssertChanged(item, () => disk.Touch(item == "a" ? "/work/t/a/b/two.json" : "/work/t/big.bin", FixtureTree.Modified.AddSeconds(1)));

    [TestMethod]
    public void FindChange_FileAddedDeepInTheDirectory_Refuses() =>
        AssertChanged("a", () => disk.Add("/work/t/a/b/new", ScanEntryKind.RegularFile, 1));

    [TestMethod]
    public void FindChange_FileGoneFromTheDirectory_IsNone()
    {
        DiskItem stored = Stored("a");
        disk.Remove("/work/t/a/one.txt");

        Assert.IsNull(new StoredItemCheck(disk).FindChange(stored));
    }

    [TestMethod]
    public void FindChange_DirectoryAboveIsAFile_Refuses() =>
        AssertChanged("a/b/two.json", () =>
        {
            disk.Remove("/work/t/a");
            disk.Add("/work/t/a", ScanEntryKind.RegularFile, 5);
        });

    [TestMethod]
    public void FindChange_DirectoryCannotBeRead_Refuses() =>
        AssertChanged("a", () => disk.OnReadDirectory = _ => throw new DirectoryReadException("denied"));

    /// <summary>Stored as 512 bytes and nothing in it: what it holds was never known, so it may go only once it is seen to be empty.</summary>
    [TestMethod]
    public void FindChange_DirectoryStoredUnreadable_RefusesUntilItIsSeenToBeEmpty()
    {
        FixtureTree then = new() { OnReadDirectory = path => ThrowIfClosed(path, "/work/t/a/b") };
        DiskItem closed = StoredIn(then, "a/b");
        FixtureTree emptied = new();
        emptied.Remove("/work/t/a/b/two.json");

        Assert.AreEqual((512L, DiskItemFlag.ReadError), (closed.ApparentSize, closed.Flag));
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, new StoredItemCheck(then).FindChange(closed));
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, new StoredItemCheck(disk).FindChange(closed));
        Assert.IsNull(new StoredItemCheck(emptied).FindChange(closed));
    }

    [TestMethod]
    public void FindChange_DirectoryStoredReadableIsUnreadableNow_Refuses() =>
        AssertChanged("empty", () => disk.OnReadDirectory = path => ThrowIfClosed(path, "/work/t/empty"));

    private static void ThrowIfClosed(string path, string closed)
    {
        if (path == closed)
        {
            throw new DirectoryReadException("permission denied");
        }
    }

    [TestMethod]
    public void FindChange_RootIsGone_IsNone()
    {
        DiskItem root = disk.ScanWith(IncludeEverythingScanFilter.Instance, "/work/t").Root!;
        disk.Remove("/work/t");

        Assert.IsNull(new StoredItemCheck(disk).FindChange(root));
    }

    [TestMethod]
    public void FindChange_RootIsALink_RefusesWhateverItLeadsTo()
    {
        DiskItem stored = Stored("big.bin");
        disk.Add("/work/t", ScanEntryKind.SymbolicLink, 0);

        Assert.AreEqual(StoredItemCheck.LinkedRootRefusal, new StoredItemCheck(disk).FindChange(stored));
    }

    /// <summary>The database keeps whole seconds, no time of an emptied file, and no size of a hard link counted elsewhere.</summary>
    [TestMethod]
    public void FindChange_WhatTheDatabaseDoesNotKeep_IsNoChange()
    {
        disk.Touch("/work/t/big.bin", FixtureTree.Modified.AddMilliseconds(700));
        Assert.IsNull(Check(File(70000)));

        disk.Add("/work/t/big.bin", ScanEntryKind.RegularFile, 0);
        Assert.IsNull(Check(File(0, DateTimeOffset.MinValue)));

        disk.AddHardLink("/work/t/big.bin", 3000, inode: 9);
        Assert.IsNull(Check(File(0, inode: 9)));
    }

    [TestMethod]
    public void FindChange_FiguresOfAnotherFile_Refuses()
    {
        disk.AddHardLink("/work/t/big.bin", 3000, inode: 9);
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, Check(File(0, inode: 8)));
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, Check(File(0)));
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, Check(File(5, DateTimeOffset.MinValue)));
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, Check(File(0, DateTimeOffset.MinValue)));

        disk.Add("/work/t/big.bin", ScanEntryKind.RegularFile, 3000);
        Assert.IsNull(Check(File(3000, inode: 8)));
    }

    [TestMethod]
    [DataRow("a::$INDEX_ALLOCATION", true)]
    [DataRow("a.", true)]
    [DataRow("a::$INDEX_ALLOCATION", false)]
    [DataRow("a.", false)]
    public void FindChange_NameThatWindowsTakesForAnother_IsRefusedThereAlone(string name, bool isWindows)
    {
        FixtureTree tree = new() { IsWindows = isWindows };
        FixtureTree then = new();
        then.Add("/work/t/" + name, ScanEntryKind.RegularFile, 1);
        DiskItem item = StoredIn(then, name);

        Assert.AreEqual(isWindows ? StoredItemCheck.AmbiguousNameRefusal : null, new StoredItemCheck(tree).FindChange(item));
    }

    /// <summary>The disk has <c>big.bin</c> for <c>BIG~1</c>, with the size and time stored for the file that was called so.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void FindChange_NameIsAShortNameOfAnotherByNow_IsRefusedOnWindows(bool isWindows)
    {
        FixtureTree tree = new() { IsWindows = isWindows };
        tree.AddShortName("/work/t/BIG~1", "/work/t/big.bin");
        DiskItem stored = StoredTilde("BIG~1");

        Assert.AreEqual(isWindows ? StoredItemCheck.AmbiguousNameRefusal : null, new StoredItemCheck(tree).FindChange(stored));

        tree.OnReadDirectory = path => ThrowIfClosed(path, "/work/t");
        Assert.AreEqual(isWindows ? StoredItemCheck.AmbiguousNameRefusal : null, new StoredItemCheck(tree).FindChange(stored));
    }

    [TestMethod]
    [DataRow("BIG~1")]
    [DataRow("big~1")]
    [DataRow(null)]
    public void FindChange_NameWithATildeThatItsDirectoryListsOrThatIsGone_IsNoChangeOnWindows(string? held)
    {
        FixtureTree tree = new() { IsWindows = true };
        if (held is not null)
        {
            tree.Add("/work/t/" + held, ScanEntryKind.RegularFile, 70000);
            tree.AddShortName("/work/t/BIG~1", "/work/t/" + held);
        }

        Assert.IsNull(new StoredItemCheck(tree).FindChange(StoredTilde("BIG~1")));
    }

    [TestMethod]
    public void FindChange_SuchANameInTheDirectory_RefusesOnWindows()
    {
        FixtureTree tree = new() { IsWindows = true };
        tree.Add("/work/t/a/dir.", ScanEntryKind.Directory, 0);
        DiskItem stored = At(tree.ScanWith(IncludeEverythingScanFilter.Instance, "/work/t").Root!, "a");

        Assert.AreEqual(StoredItemCheck.ChangedRefusal, new StoredItemCheck(tree).FindChange(stored));
    }

    /// <summary>An archive is stored as a directory: on the disk it is still the file, and what it holds is nowhere there.</summary>
    [TestMethod]
    [DataRow("a/x.zip")]
    [DataRow("a")]
    public void FindChange_BrowsedArchive_IsComparedAsTheFileItIs(string item)
    {
        const string Archive = "/work/t/a/x.zip";
        disk.Add(Archive, ScanEntryKind.RegularFile, 100);
        DiskItem stored = StoredWithArchives(item);
        Assert.IsTrue(((DiskDirectory)StoredWithArchives("a/x.zip")).IsOfArchive);

        Assert.IsNull(Check(stored));

        disk.Add(Archive, ScanEntryKind.RegularFile, 101);
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, Check(stored));

        disk.Add(Archive, ScanEntryKind.RegularFile, 100);
        disk.Touch(Archive, FixtureTree.Modified.AddSeconds(1));
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, Check(stored));

        disk.Add(Archive, ScanEntryKind.Directory, 100);
        Assert.AreEqual(StoredItemCheck.ChangedRefusal, Check(stored));
    }

    private void AssertChanged(string item, Action change)
    {
        DiskItem stored = Stored(item);
        change();

        Assert.AreEqual(StoredItemCheck.ChangedRefusal, new StoredItemCheck(disk).FindChange(stored));
    }

    private string? Find(string item) => new StoredItemCheck(disk).FindChange(Stored(item));

    private string? Check(DiskItem item) => new StoredItemCheck(disk).FindChange(item);

    private DiskItem Stored(string item) => StoredIn(disk, item);

    // A zip file holding nothing is its end record alone.
    private DiskItem StoredWithArchives(string item)
    {
        ScanOptions options = new() { BrowseArchives = true, OpenArchive = _ => new MemoryStream([(byte)'P', (byte)'K', 5, 6, .. new byte[18]]) };
        return At(new DirectoryScanner(disk, IncludeEverythingScanFilter.Instance, options).ScanAsync(["/work/t"], CancellationToken.None).GetAwaiter().GetResult().Root!, item);
    }

    private static DiskItem StoredIn(FixtureTree tree, string item) => At(tree.ScanWith(IncludeEverythingScanFilter.Instance, "/work/t").Root!, item);

    private static DiskItem At(DiskItem root, string path) =>
        path.Split('/').Aggregate(root, (above, name) => ((DiskDirectory)above).Children.Single(child => child.Name == name));

    // A file that was called so when it was scanned.
    private static DiskItem StoredTilde(string name)
    {
        FixtureTree then = new();
        then.Add("/work/t/" + name, ScanEntryKind.RegularFile, 70000);
        return StoredIn(then, name);
    }

    // big.bin as another scan found it, a hard link when it is given an inode.
    private static DiskItem File(long size, DateTimeOffset? modified = null, ulong? inode = null)
    {
        const string Path = "/work/t/big.bin";
        FixtureTree then = new();
        if (inode is ulong number)
        {
            then.AddHardLink(Path, size, number);
        }
        else
        {
            then.Add(Path, ScanEntryKind.RegularFile, size);
        }

        then.Touch(Path, modified ?? FixtureTree.Modified);
        return StoredIn(then, "big.bin");
    }
}
