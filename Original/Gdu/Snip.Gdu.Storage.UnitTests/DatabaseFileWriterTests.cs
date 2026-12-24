using Snip.Gdu.Scanner;
using Snip.SideEffects;

namespace Snip.Gdu.Storage;

/// <summary>What happens to a database whose path another program changes while a scan runs. The files are in a temporary directory.</summary>
[TestClass]
public sealed class DatabaseFileWriterTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-writer-").FullName;
    private readonly AlteredScanFileSystem _files = new();

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string DatabasePath => Path.Join(_directory, "x.sqlite");

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Prepare_PipeSocketOrDevice_IsRefusedAndKept(bool replace)
    {
        File.WriteAllText(DatabasePath, string.Empty);
        _files.See = _ => AlteredScanFileSystem.PipeAt(DatabasePath);

        Assert.AreEqual($"refusing to use {DatabasePath} as the database: it is not a regular file", NewDatabase().Prepare(replace));

        AssertOnlyFileHolds(string.Empty);
    }

    [TestMethod]
    public void StoreScan_AnotherFilePutThereMeanwhile_IsKeptAndTheScanShown()
    {
        ScanOutcome shown = StoreWhile(() => File.WriteAllText(DatabasePath, "theirs"));

        Assert.IsNotNull(shown.Root);
        AssertOnlyFileHolds("theirs");
    }

    [TestMethod]
    public void StoreScan_PipePutThereMeanwhile_IsKeptAndTheScanShown()
    {
        ScanOutcome shown = StoreWhile(() =>
        {
            File.WriteAllText(DatabasePath, string.Empty);
            _files.See = _ => AlteredScanFileSystem.PipeAt(DatabasePath);
        });

        Assert.IsNotNull(shown.Root);
        AssertOnlyFileHolds(string.Empty);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void StoreScan_LinkToADatabasePutThereMeanwhile_IsKeptWithItsTarget()
    {
        string target = Path.Join(_directory, "target");
        byte[] before = [];

        StoreWhile(() =>
        {
            File.Move(DatabasePath, target);
            before = File.ReadAllBytes(target);
            File.CreateSymbolicLink(DatabasePath, "target");
        });

        Assert.AreEqual("target", new FileInfo(DatabasePath).LinkTarget);
        Assert.AreSequenceEqual(before, File.ReadAllBytes(target));
        Assert.HasCount(2, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void StoreScan_DatabaseRemovedMeanwhile_IsMadeAgain()
    {
        StoreWhile(() => File.Delete(DatabasePath));

        Assert.IsNotNull(NewDatabase().Load("/r").Root);
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void StoreScan_DirectoryRemovedMeanwhile_StillShowsTheScan()
    {
        ScanOutcome shown = StoreWhile(() => Directory.Delete(_directory, recursive: true));

        Assert.IsNotNull(shown.Root);
        Assert.IsFalse(Directory.Exists(_directory));
    }

    [TestMethod]
    public void StoreChanges_PipePutThereMeanwhile_IsKept()
    {
        ScanDatabase database = NewDatabase();
        Assert.IsNull(database.Prepare(replace: true));
        DiskItem root = database.StoreScan("/r", Scan, () => false).Root!;
        File.WriteAllText(DatabasePath, string.Empty);
        _files.See = _ => AlteredScanFileSystem.PipeAt(DatabasePath);

        Assert.AreEqual($"another program has changed {DatabasePath}", database.StoreChanges(root));

        AssertOnlyFileHolds(string.Empty);
    }

    [TestMethod]
    public void Prepare_SideEffectsRefused_LeavesTheDatabase()
    {
        File.WriteAllText(DatabasePath, string.Empty);
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => NewDatabase().Prepare(replace: true));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => NewDatabase().Prepare(replace: false));

        AssertOnlyFileHolds(string.Empty);
    }

    private static ScanOutcome Scan() => new(new DiskDirectory("/r", new ScanEntry("r", "/r", ScanEntryKind.Directory, 0, 0, DateTimeOffset.UnixEpoch)), null, []);

    private ScanDatabase NewDatabase() => new(DatabasePath, windows: false, '/', _files);

    private ScanOutcome StoreWhile(Action change)
    {
        ScanDatabase database = NewDatabase();
        Assert.IsNull(database.Prepare(replace: true));
        return database.StoreScan(
            "/r",
            () =>
            {
                change();
                return Scan();
            },
            () => false);
    }

    private void AssertOnlyFileHolds(string content)
    {
        Assert.AreEqual(DatabasePath, Directory.GetFileSystemEntries(_directory).Single());
        Assert.AreEqual(content, File.ReadAllText(DatabasePath));
    }
}
