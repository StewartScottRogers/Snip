using Snip.Gdu.Scanner;
using Snip.Gdu.Storage.Sqlite;
using Snip.SideEffects;

namespace Snip.Gdu.Storage;

/// <summary>What the terminal UI does to a database: stopped scans, and items deleted from a stored tree. The files are in a temporary directory.</summary>
[TestClass]
public sealed class ScanDatabaseChangeTests : IDisposable
{
    private static readonly DateTimeOffset Modified = new(2024, 5, 6, 7, 8, 9, TimeSpan.Zero);

    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-storage-change-").FullName;

    public void Dispose()
    {
        if (File.Exists(DatabasePath))
        {
            File.SetAttributes(DatabasePath, FileAttributes.Normal);
        }

        Directory.Delete(_directory, recursive: true);
    }

    private string DatabasePath => Path.Join(_directory, "x.sqlite");

    [TestMethod]
    [DataRow(true, "stopped")]
    [DataRow(false, "complete")]
    public void StoreScan_ScanThatCanBeStopped_IsStoredAsItEndedAndReadable(bool isStopped, string state)
    {
        ScanDatabase database = Prepared();

        ScanOutcome stored = database.StoreScan("/r", () => new ScanOutcome(Tree(), null, []), () => isStopped);

        Assert.AreEqual(state, StateInFile());
        Assert.AreEqual(3, ((DiskDirectory)stored.Root!).Children.Count);
        Assert.AreEqual(642, NewDatabase().Load("/r").Root!.ApparentSize);
    }

    [TestMethod]
    public void StoreChanges_ItemDeleted_IsGoneWithItsSizeTakenOffEveryDirectoryAbove()
    {
        ScanDatabase database = Prepared();
        DiskDirectory root = Stored(database);
        DiskDirectory directory = (DiskDirectory)Child(root, "d");
        directory.Remove(Child(directory, "g"));

        Assert.IsNull(database.StoreChanges(root));

        DiskDirectory loaded = (DiskDirectory)NewDatabase().Load("/r").Root!;
        Assert.AreEqual((612L, 200L, 4L), (loaded.ApparentSize, loaded.DiskUsage, loaded.ItemCount));
        Assert.AreEqual((0L, 0L, 1L), (Child(loaded, "d").ApparentSize, Child(loaded, "d").DiskUsage, Child(loaded, "d").ItemCount));
        Assert.IsEmpty(((DiskDirectory)Child(loaded, "d")).Children);
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void StoreChanges_FileEmptied_IsStoredWithoutSizeAndTime()
    {
        ScanDatabase database = Prepared();
        DiskDirectory root = Stored(database);
        DiskDirectory directory = (DiskDirectory)Child(root, "d");
        directory.ReplaceWithEmptyFile((DiskFile)Child(directory, "g"));

        Assert.IsNull(database.StoreChanges(root));

        DiskItem emptied = Child(Child((DiskDirectory)NewDatabase().Load("/r").Root!, "d"), "g");
        Assert.AreEqual((0L, 0L, DateTimeOffset.MinValue), (emptied.ApparentSize, emptied.DiskUsage, emptied.ModificationTime));
    }

    [TestMethod]
    public void StoreChanges_StoppedScan_StaysStopped()
    {
        ScanDatabase database = Prepared();
        database.StoreScan("/r", () => new ScanOutcome(Tree(), null, []), () => true);
        ScanDatabase later = NewDatabase();
        DiskDirectory root = (DiskDirectory)later.Load("/r").Root!;
        root.Remove(Child(root, "d"));

        Assert.IsNull(later.StoreChanges(root));

        Assert.AreEqual("stopped", StateInFile());
    }

    /// <summary>gdu counts the link it met first, which need not be the first by name.</summary>
    [TestMethod]
    public void StoreChanges_HardLinks_KeepsTheOneThatIsCounted()
    {
        ScanDatabase database = Prepared();
        WriteRows(
            new StoredItem(1, null, "r", true, 100, 100, 0, 4, 0, ' '),
            new StoredItem(2, 1, "a", false, 0, 0, 0, 1, 77, 'H'),
            new StoredItem(3, 1, "b", false, 100, 100, 0, 1, 77, 'H'),
            new StoredItem(4, 1, "c", false, 0, 0, 0, 1, 0, ' '));
        DiskDirectory root = (DiskDirectory)database.Load("/r").Root!;
        root.Remove(Child(root, "c"));

        Assert.IsNull(database.StoreChanges(root));

        DiskDirectory loaded = (DiskDirectory)NewDatabase().Load("/r").Root!;
        Assert.AreEqual((100L, 0L, 100L), (loaded.ApparentSize, Child(loaded, "a").ApparentSize, Child(loaded, "b").ApparentSize));
        Assert.AreEqual(77UL, ((DiskFile)Child(loaded, "a")).Inode);
    }

    [TestMethod]
    public void StoreChanges_AnotherTree_IsNotStored()
    {
        ScanDatabase database = Prepared();
        byte[] empty = File.ReadAllBytes(DatabasePath);

        Assert.IsNull(database.StoreChanges(Tree()));
        Assert.AreSequenceEqual(empty, File.ReadAllBytes(DatabasePath));

        Stored(database);
        byte[] stored = File.ReadAllBytes(DatabasePath);

        Assert.IsNull(database.StoreChanges(Tree()));
        Assert.AreSequenceEqual(stored, File.ReadAllBytes(DatabasePath));
    }

    [TestMethod]
    public void StoreChanges_AnotherProgramHasChangedTheDatabase_LeavesIt()
    {
        ScanDatabase database = Prepared();
        DiskDirectory root = Stored(database);
        File.WriteAllText(DatabasePath, "theirs");

        Assert.AreEqual($"another program has changed {DatabasePath}", database.StoreChanges(root));

        Assert.AreEqual("theirs", File.ReadAllText(DatabasePath));
    }

    [TestMethod]
    [DataRow("-journal")]
    [DataRow("-wal")]
    public void StoreChanges_AnotherProgramIsChangingTheDatabase_LeavesIt(string suffix)
    {
        ScanDatabase database = Prepared();
        DiskDirectory root = Stored(database);
        byte[] before = File.ReadAllBytes(DatabasePath);
        File.WriteAllText(DatabasePath + suffix, "x");

        Assert.AreEqual($"{DatabasePath}{suffix} holds a change another program has not finished", database.StoreChanges(root));
        Assert.AreSequenceEqual(before, File.ReadAllBytes(DatabasePath));

        File.WriteAllText(DatabasePath + suffix, string.Empty);
        Assert.IsNull(database.StoreChanges(root));
    }

    [TestMethod]
    public void StoreChanges_DatabaseIsGone_IsNotMadeAgain()
    {
        ScanDatabase database = Prepared();
        DiskDirectory root = Stored(database);
        File.Delete(DatabasePath);

        StringAssert.StartsWith(database.StoreChanges(root), $"open {DatabasePath}: ");

        Assert.IsEmpty(Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(true)]
    [DataRow(false)]
    public void StoreChanges_DatabaseIsReadOnlyOrLocked_LeavesIt(bool isReadOnly)
    {
        ScanDatabase database = Prepared();
        DiskDirectory root = Stored(database);
        byte[] before = File.ReadAllBytes(DatabasePath);
        FileStream? locked = isReadOnly ? null : new FileStream(DatabasePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        File.SetAttributes(DatabasePath, isReadOnly ? FileAttributes.ReadOnly : FileAttributes.Normal);

        string? failure = database.StoreChanges(root);
        locked?.Dispose();

        StringAssert.StartsWith(failure, $"open {DatabasePath}: ");
        Assert.AreSequenceEqual(before, File.ReadAllBytes(DatabasePath));
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void StoreChanges_SideEffectsRefused_LeavesTheDatabase()
    {
        ScanDatabase database = Prepared();
        DiskDirectory root = Stored(database);
        byte[] before = File.ReadAllBytes(DatabasePath);
        root.Remove(Child(root, "d"));
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.IsNotNull(database.StoreChanges(root));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => database.StoreScan("/r", () => new ScanOutcome(Tree(), null, []), () => false));

        Assert.AreSequenceEqual(before, File.ReadAllBytes(DatabasePath));
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void Close_WhileScanning_LeavesTheAnalysisIncomplete()
    {
        ScanDatabase database = Prepared();

        ScanOutcome shown = database.StoreScan(
            "/r",
            () =>
            {
                database.Close();
                return new ScanOutcome(Tree(), null, []);
            },
            () => true);

        Assert.IsNotNull(shown.Root);
        Assert.AreEqual("the run has ended", database.StoreChanges(shown.Root));
        Assert.AreEqual("reading stored analysis: /r: the stored analysis is incomplete, scan again", NewDatabase().Load("/r").Error);
    }

    [TestMethod]
    public void Load_DatabaseIsGoneSinceItWasFound_SaysSo() =>
        StringAssert.StartsWith(NewDatabase().Load("/r").Error, $"reading stored analysis: reading the database: open {DatabasePath}: ");

    /// <summary>Snip never runs a trigger another program put in the database, and writes the tables gdu makes alone.</summary>
    [TestMethod]
    public void StoreChanges_DatabaseWithATrigger_WritesItWithoutTheTrigger()
    {
        ScanDatabase database = Prepared();
        Stored(database);
        byte[] whole = File.ReadAllBytes(DatabasePath);

        // The index's schema record made that of a trigger: as long, and of no page.
        int type = whole.AsSpan().IndexOf("index"u8);
        "trigr"u8.CopyTo(whole.AsSpan(type));
        File.WriteAllBytes(DatabasePath, whole);
        ScanDatabase later = NewDatabase();
        DiskItem root = later.Load("/r").Root!;

        Assert.IsNull(later.StoreChanges(root));

        Assert.AreEqual(-1, File.ReadAllBytes(DatabasePath).AsSpan().IndexOf("trigr"u8));
        Assert.IsNotNull(NewDatabase().Load("/r").Root);
    }

    private static DiskItem Child(DiskItem directory, string name) => ((DiskDirectory)directory).Children.Single(child => child.Name == name);

    private static ScanEntry Entry(string path, ScanEntryKind kind, long size = 0) => new(Path.GetFileName(path), path, kind, size, size * 2, Modified);

    // Under /r: f (100 bytes), d/g (30) and the empty directory e, which gdu counts as 512.
    private static DiskDirectory Tree()
    {
        DiskDirectory root = new("/r", Entry("/r", ScanEntryKind.Directory));
        DiskDirectory directory = new("d", Entry("/r/d", ScanEntryKind.Directory));
        directory.Add(new DiskFile("g", Entry("/r/d/g", ScanEntryKind.RegularFile, 30)));
        root.Add(directory);
        root.Add(new DiskDirectory("e", Entry("/r/e", ScanEntryKind.Directory)));
        root.Add(new DiskFile("f", Entry("/r/f", ScanEntryKind.RegularFile, 100)));
        DiskUsageTotals.Compute(root, filteringFiles: false);
        return root;
    }

    private static DiskDirectory Stored(ScanDatabase database) =>
        (DiskDirectory)database.StoreScan("/r", () => new ScanOutcome(Tree(), null, []), () => false).Root!;

    private ScanDatabase NewDatabase() => new(DatabasePath, OperatingSystem.IsWindows(), '/');

    private ScanDatabase Prepared()
    {
        ScanDatabase database = NewDatabase();
        Assert.IsNull(database.Prepare(replace: true));
        return database;
    }

    private void WriteRows(params StoredItem[] items)
    {
        using FileStream file = new(DatabasePath, FileMode.Create);
        GduSqliteDatabase.Write(file, new AnalysisRecord("/r", AnalysisRecord.Complete), items);
    }

    private string StateInFile()
    {
        using FileStream file = File.OpenRead(DatabasePath);
        return AnalysisRecord.Parse(GduSqliteDatabase.ReadMetadata(new SqliteDatabaseReader(file))[GduSqliteDatabase.AnalysisKey])!.State;
    }
}
