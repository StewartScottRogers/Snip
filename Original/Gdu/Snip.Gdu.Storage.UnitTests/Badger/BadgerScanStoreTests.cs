using System.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;
using Snip.SideEffects;

namespace Snip.Gdu.Storage.Badger;

/// <summary><c>--db x.badger</c> through <see cref="ScanDatabase"/>. The database is in a temporary directory; the scans are built in memory under /r.</summary>
[TestClass]
public sealed class BadgerScanStoreTests : IDisposable
{
    private const string OtherVersion = "reading stored analysis: the database was written by another version of gdu, scan again to replace it";

    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-badgerstore-").FullName;
    private readonly AlteredScanFileSystem _files = new();

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Database => Path.Join(_directory, "x.badger");

    [TestMethod]
    public void StoreScan_Tree_LoadsBack()
    {
        ScanDatabase database = Prepared();
        ScanOutcome scanned = Outcome(Tree());

        ScanOutcome stored = database.StoreScan(Entry(), () => scanned);
        ScanOutcome loaded = New().Load("/r");

        Assert.AreSame(scanned, stored);
        DiskDirectory root = (DiskDirectory)loaded.Root!;
        CollectionAssert.AreEqual(new[] { "f", "d" }, root.Children.Select(child => child.Name).ToArray());
        Assert.AreEqual((scanned.Root!.ApparentSize, scanned.Root.ItemCount), (root.ApparentSize, root.ItemCount));
        Assert.AreEqual("/r/d/g", ((DiskDirectory)root.Children[1]).Children[0].FullPath);
    }

    [TestMethod]
    public void Prepare_AgainWithAScan_ReplacesTheDatabase_AndWithoutLeavesIt()
    {
        Prepared().StoreScan(Entry(), () => Outcome(Tree()));
        string[] before = Names();

        Assert.IsNull(New().Prepare(replace: false));
        CollectionAssert.AreEqual(before, Names());
        Assert.IsNull(New().Prepare(replace: true));
        CollectionAssert.AreEqual(new[] { "MANIFEST" }, Names());
    }

    [TestMethod]
    public void Prepare_ForeignFileOrUnremovableOrUnusablePath_StopsTheRun()
    {
        Directory.CreateDirectory(Database);
        File.WriteAllText(Path.Join(Database, "foo"), "x");
        Assert.AreEqual($"refusing to use {Database} as the database: foo is not a file of a badger database", New().Prepare(replace: true));

        File.Delete(Path.Join(Database, "foo"));
        File.WriteAllText(Path.Join(Database, "MANIFEST"), "x");
        File.WriteAllText(Path.Join(Database, "LOCK"), "x");
        using FileStream held = new(Path.Join(Database, "LOCK"), FileMode.Open, FileAccess.Read, FileShare.None);
        Assert.AreEqual("removing the previous database: another process is using this badger database", New().Prepare(replace: true));
        Assert.AreEqual(
            $"reading stored analysis: reading the database: opening the badger database {Database}: Another process is using this Badger database",
            New().Load("/r").Error);
        Assert.IsNotNull(new ScanDatabase("x\0.badger", windows: false, '/').Prepare(replace: true));
    }

    [TestMethod]
    public void StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame()
    {
        File.WriteAllText(Path.Join(_directory, "file"), "x");
        ScanDatabase database = new(Path.Join(_directory, "file", "x.badger"), windows: false, '/', _files);

        Assert.IsNull(database.Prepare(replace: true));
        ScanOutcome outcome = database.StoreScan(Entry(), () => Outcome(Tree()));

        Assert.IsNotNull(outcome.Root);
    }

    [TestMethod]
    public void StoreScan_DamagedDatabaseOrNoTree_GivesWhatTheScanGave()
    {
        ScanDatabase database = Prepared();
        File.WriteAllText(Path.Join(Database, "MANIFEST"), "junk");
        ScanOutcome failed = new(null, "no", []);

        Assert.AreSame(failed, database.StoreScan("/r", () => failed, () => false));
        CollectionAssert.AreEqual(new[] { "MANIFEST" }, Names());
    }

    [TestMethod]
    public void Load_StoppedScan_IsShownAndAnUnfinishedOneIsNot()
    {
        ScanDatabase database = Prepared();
        database.StoreScan("/r", () => Outcome(Tree()), () => true);
        Assert.IsNotNull(New().Load("/r").Root);

        database = Prepared();
        Assert.ThrowsExactly<InvalidOperationException>(() => database.StoreScan("/r", () => throw new InvalidOperationException(), () => false));
        Assert.AreEqual("reading stored analysis: /r: the stored analysis is incomplete, scan again", New().Load("/r").Error);
    }

    [TestMethod]
    public void Load_WhatIsNotThere_SaysWhatGduSays()
    {
        Assert.AreEqual("reading stored analysis: the database holds no analysis of /r", New().Load("/r").Error);
        Prepared().StoreScan(Entry(), () => Outcome(Tree()));

        Assert.AreEqual("reading stored analysis: the database holds no analysis of /s, it holds the analysis of /r", New().Load("/s").Error);
    }

    [TestMethod]
    [DataRow(null, null, "reading stored analysis: the database holds no analysis of /r")]
    [DataRow(null, 2L, OtherVersion)]
    [DataRow("junk", null, OtherVersion)]
    [DataRow("""{"format":1,"root":"/r","state":"complete"}""", null, OtherVersion)]
    [DataRow("""{"format":2,"root":"/r","state":"complete"}""", null, "reading stored analysis: the database holds no analysis of /r")]
    [DataRow("""{"format":2,"root":"/r","state":"complete"}""", 3L, OtherVersion)]
    public void Load_WhatAnotherVersionLeft_SaysWhatGduSays(string? info, long? recordFormat, string expected)
    {
        Prepared();
        List<(byte[] Key, byte[] Value)> pairs = [];
        if (info is not null)
        {
            pairs.Add(([0, .. "analysis"u8], Encoding.UTF8.GetBytes(info)));
        }

        if (recordFormat is long format)
        {
            pairs.Add(("/r"u8.ToArray(), new GduRecord { Format = format }.ToBytes()));
        }

        Assert.IsNull(BadgerDatabaseWriter.Append(Database, new SystemScanFileSystem().ReadDirectory(Database), 1, pairs));

        Assert.AreEqual(expected, New().Load("/r").Error);
    }

    [TestMethod]
    public void Load_AnyByteChanged_LoadsOrFails()
    {
        Prepared().StoreScan(Entry(), () => Outcome(Tree()));
        foreach (string file in Directory.GetFiles(Database))
        {
            byte[] content = File.ReadAllBytes(file);
            for (int at = 0; at < content.Length; at++)
            {
                byte[] changed = [.. content];
                changed[at] ^= 0x81;
                File.WriteAllBytes(file, changed);
                ScanOutcome outcome = New().Load("/r");
                Assert.IsTrue(outcome.Root is not null || outcome.Error is not null);
            }

            File.WriteAllBytes(file, content);
        }
    }

    [TestMethod]
    public void StoreChanges_AfterADeletion_WritesTheTreeAgain()
    {
        ScanDatabase database = Prepared();
        DiskDirectory tree = Tree();
        database.StoreScan(Entry(), () => Outcome(tree));
        Assert.IsNull(database.StoreChanges(new DiskDirectory("/o", Scan("/o", ScanEntryKind.Directory))));
        tree.Remove(tree.Children[0]);

        Assert.IsNull(database.StoreChanges(tree));
        Assert.IsNull(database.StoreChanges(tree));

        Assert.HasCount(1, ((DiskDirectory)New().Load("/r").Root!).Children);
    }

    [TestMethod]
    public void StoreChanges_AfterLoading_WritesTheTreeAgain()
    {
        Prepared().StoreScan(Entry(), () => Outcome(Tree()));
        ScanDatabase database = New();
        DiskDirectory tree = (DiskDirectory)database.Load("/r").Root!;
        tree.Remove(tree.Children[0]);

        Assert.IsNull(database.StoreChanges(tree));

        Assert.HasCount(1, ((DiskDirectory)New().Load("/r").Root!).Children);
    }

    [TestMethod]
    public void StoreChanges_ChangedByAnotherHeldRefusedOrClosed_LeavesTheDatabase()
    {
        ScanDatabase database = Prepared();
        DiskDirectory tree = Tree();
        database.StoreScan(Entry(), () => Outcome(tree));
        string[] before = Names();

        using (SideEffectGate.StartRefusing())
        {
            Assert.IsNotNull(database.StoreChanges(tree));
        }

        using (FileStream held = new(Path.Join(Database, "LOCK"), FileMode.Create, FileAccess.Write, FileShare.None))
        {
            Assert.AreEqual("another process is using this badger database", database.StoreChanges(tree));
        }

        File.Delete(Path.Join(Database, "LOCK"));
        CollectionAssert.AreEqual(before, Names());
        database.Close();
        Assert.AreEqual("the run has ended", database.StoreChanges(tree));
        File.WriteAllText(Path.Join(Database, "DISCARD"), "x");
        Assert.AreEqual($"another program has changed {Database}", database.StoreChanges(tree));
        _files.See = entry => entry is { Kind: ScanEntryKind.Directory } ? entry with { FullPath = "gone" } : null;
        Assert.IsNotNull(database.StoreChanges(tree));
    }

    [TestMethod]
    public void StoreChanges_NothingStoredOrLoaded_LeavesTheDatabase() => Assert.IsNull(Prepared().StoreChanges(Tree()));

    [TestMethod]
    public void StoreChanges_AFileNowInTheDatabasesPlace_SaysItChanged()
    {
        ScanDatabase database = Prepared();
        DiskDirectory tree = Tree();
        database.StoreScan(Entry(), () => Outcome(tree));
        foreach (string file in Directory.GetFiles(Database))
        {
            File.Delete(file);
        }

        Directory.Delete(Database);
        File.WriteAllText(Database, "x");

        Assert.AreEqual($"another program has changed {Database}", database.StoreChanges(tree));
    }

    [TestMethod]
    public void EverythingThatWrites_SideEffectsRefused_LeavesTheDatabase()
    {
        Prepared().StoreScan(Entry(), () => Outcome(Tree()));
        string[] before = Names();
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => New().Prepare(replace: true));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => New().StoreScan("/r", () => Outcome(Tree()), () => false));
        Assert.IsNull(New().Prepare(replace: false));
        Assert.IsNotNull(New().Load("/r").Root);

        CollectionAssert.AreEqual(before, Names());
    }

    private ScanDatabase New() => new(Database, windows: false, '/', _files);

    private ScanDatabase Prepared()
    {
        ScanDatabase database = New();
        Assert.IsNull(database.Prepare(replace: true));
        return database;
    }

    private string[] Names() => [.. Directory.GetFiles(Database).Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal)];

    private static ScanEntry Scan(string path, ScanEntryKind kind) => new(Path.GetFileName(path), path, kind, 10, 20, DateTimeOffset.UnixEpoch);

    private static ScanEntry Entry() => Scan("/r", ScanEntryKind.Directory);

    private static ScanOutcome Outcome(DiskDirectory tree) => new(tree, null, []);

    private static DiskDirectory Tree()
    {
        DiskDirectory root = new("/r", Entry());
        DiskDirectory sub = new("d", Scan("/r/d", ScanEntryKind.Directory));
        sub.Add(new DiskFile("g", Scan("/r/d/g", ScanEntryKind.RegularFile)));
        root.Add(new DiskFile("f", Scan("/r/f", ScanEntryKind.RegularFile)));
        root.Add(sub);
        return root;
    }
}
