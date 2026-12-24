using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// Deleting and emptying on a real disk below a root given by its 8.3 short name, with the check a database asks for (ADR-0389).
/// Inconclusive where the disk makes no short names.
/// </summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class ShortNameDeletionTests
{
    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-delete-short-").FullName;

    [TestInitialize]
    public void CreateTree()
    {
        foreach (string file in new[] { @"long folder name\sub folder\deep", @"long folder name\first file.txt", @"long folder two\sub folder\deep", @"long folder two\first file.txt" })
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathOf(file))!);
            File.WriteAllText(PathOf(file), "bytes");
        }

        if (!Directory.Exists(PathOf("LONGFO~1")))
        {
            Assert.Inconclusive("The disk of the temporary directory makes no short names.");
        }
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(top, recursive: true);

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Delete_BelowAShortRoot_DeletesTheItemAlone(bool inParallel)
    {
        DiskDirectory root = await ScanAsync("LONGFO~1");
        Assert.AreEqual(PathOf("LONGFO~1"), root.FullPath);

        Assert.IsNull(Do(Child(root, "sub folder"), DeletionMode.Delete, inParallel).Failure);
        Assert.IsNull(Do(Child(root, "first file.txt"), DeletionMode.Empty, inParallel).Failure);

        Assert.IsFalse(Path.Exists(PathOf(@"long folder name\sub folder")));
        Assert.AreEqual(0, new FileInfo(PathOf(@"long folder name\first file.txt")).Length);
        Assert.AreEqual("bytes", File.ReadAllText(PathOf(@"long folder two\sub folder\deep")));
        Assert.AreEqual("bytes", File.ReadAllText(PathOf(@"long folder two\first file.txt")));
    }

    /// <summary>What was scanned as <c>REPORT~1.TXT</c> is gone, and Windows gives that short name to another file of the same size and time.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task DeleteOrEmpty_NameIsTheShortNameOfAnotherFileByNow_IsRefused(bool isDeleted)
    {
        string scanned = PathOf(@"long folder name\REPORT~1.TXT");
        string other = PathOf(@"long folder name\report of May.txt");
        DateTime modified = new(2026, 5, 5, 10, 20, 30, DateTimeKind.Utc);
        File.WriteAllText(scanned, "bytes");
        File.SetLastWriteTimeUtc(scanned, modified);
        DiskItem item = Child(await ScanAsync("LONGFO~1"), "REPORT~1.TXT");
        File.Delete(scanned);
        File.WriteAllText(other, "other");
        File.SetLastWriteTimeUtc(other, modified);
        Assert.AreEqual("other", File.ReadAllText(scanned));

        Assert.AreEqual(StoredItemCheck.AmbiguousNameRefusal, Do(item, isDeleted ? DeletionMode.Delete : DeletionMode.Empty, inParallel: false).Failure);

        Assert.AreEqual("other", File.ReadAllText(other));
    }

    private static DeletionOutcome Do(DiskItem item, DeletionMode mode, bool inParallel) =>
        new ItemDeleter(new WindowsDeletionFiles(), inParallel, new StoredItemCheck(new SystemScanFileSystem()).FindChange).Prepare(item, mode)();

    private static DiskItem Child(DiskDirectory directory, string name) => directory.Children.Single(child => child.Name == name);

    private async Task<DiskDirectory> ScanAsync(string root)
    {
        DirectoryScanner scanner = new(new SystemScanFileSystem(), IncludeEverythingScanFilter.Instance, new ScanOptions());
        return Assert.IsInstanceOfType<DiskDirectory>((await scanner.ScanAsync([PathOf(root)], CancellationToken.None)).Root);
    }

    private string PathOf(string path) => Path.Join(top, path);
}
