using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// Deleting and emptying below a scanned root that is itself a link or junction, on temporary directories: <c>root</c> leads
/// to <c>real</c>, whose directory <c>a</c> holds a link to <c>out</c> (and, on Windows, a junction to it). As the pinned
/// gdu.exe does (ADR-0214), only what was selected goes, from <c>real</c> alone.
/// </summary>
[TestClass]
public sealed class LinkedRootDeletionTests
{
    private const string Whole = "beside out/precious out/sub/deep real/a/b/two real/a/one real/big";

    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-delete-linked-root-").FullName;

    /// <summary>Gets what the root is: a junction is tried where there are any.</summary>
    public static IEnumerable<object[]> RootsAndWays =>
        from isJunction in OperatingSystem.IsWindows() ? new[] { false, true } : [false]
        from inParallel in new[] { false, true }
        select new object[] { isJunction, inParallel };

    [TestInitialize]
    public void CreateTree()
    {
        foreach (string file in Whole.Split(' '))
        {
            string path = PathOf(file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, file);
        }

        Directory.CreateSymbolicLink(PathOf("real/a/link"), PathOf("out"));
        if (OperatingSystem.IsWindows())
        {
            DirectoryJunction.Create(PathOf("real/a/junction"), PathOf("out"));
        }
    }

    [TestCleanup]
    public void DeleteTree() => DirectoryJunction.DeleteTree(top);

    [TestMethod]
    [DynamicData(nameof(RootsAndWays))]
    public async Task Delete_DirectoryBelowALinkedRoot_DeletesItAloneAndNotWhatItsLinksLeadTo(bool isJunction, bool inParallel)
    {
        DiskDirectory root = await ScanLinkedRootAsync(isJunction);

        Assert.IsNull(Do(Child(root, "a"), DeletionMode.Delete, inParallel).Failure);

        Assert.AreEqual("beside out/precious out/sub/deep real/big", FilesLeft());
        Assert.IsTrue(Path.Exists(PathOf("root")));
        Assert.IsFalse(Path.Exists(PathOf("real/a")));
    }

    [TestMethod]
    [DynamicData(nameof(RootsAndWays))]
    public async Task Empty_DirectoryBelowALinkedRoot_KeepsTheDirectoryAndWhatItsLinksLeadTo(bool isJunction, bool inParallel)
    {
        DiskDirectory root = await ScanLinkedRootAsync(isJunction);

        Assert.IsNull(Do(Child(root, "a"), DeletionMode.Empty, inParallel).Failure);

        Assert.AreEqual("beside out/precious out/sub/deep real/big", FilesLeft());
        Assert.IsEmpty(Directory.GetFileSystemEntries(PathOf("real/a")));
    }

    [TestMethod]
    [DynamicData(nameof(RootsAndWays))]
    public async Task Empty_LinkedRoot_EmptiesWhatItLeadsToAndKeepsBoth(bool isJunction, bool inParallel)
    {
        DiskDirectory root = await ScanLinkedRootAsync(isJunction);

        Assert.IsNull(Do(root, DeletionMode.Empty, inParallel).Failure);

        Assert.AreEqual("beside out/precious out/sub/deep", FilesLeft());
        Assert.IsTrue(Path.Exists(PathOf("root")));
        Assert.IsEmpty(Directory.GetFileSystemEntries(PathOf("real")));
    }

    [TestMethod]
    [DynamicData(nameof(RootsAndWays))]
    public async Task Delete_LinkedRoot_IsRefused(bool isJunction, bool inParallel)
    {
        DiskDirectory root = await ScanLinkedRootAsync(isJunction);

        Assert.AreEqual("a scanned root cannot be removed", Do(root, DeletionMode.Delete, inParallel).Failure);

        Assert.IsTrue(Path.Exists(PathOf("root")));
        Assert.AreEqual(Whole, FilesLeft());
    }

    [TestMethod]
    [DynamicData(nameof(RootsAndWays))]
    public async Task Delete_LinksBelowALinkedRoot_DeletesTheLinksAlone(bool isJunction, bool inParallel)
    {
        DiskDirectory directory = (DiskDirectory)Child(await ScanLinkedRootAsync(isJunction), "a");

        foreach (DiskItem link in directory.Children.Where(child => child.Name is "link" or "junction").ToArray())
        {
            Assert.AreEqual("only regular files can be emptied", Do(link, DeletionMode.Empty, inParallel).Failure);
            Assert.IsNull(Do(link, DeletionMode.Delete, inParallel).Failure);
            Assert.IsFalse(Path.Exists(PathOf("real/a/" + link.Name)));
        }

        Assert.AreEqual(Whole, FilesLeft());
    }

    [TestMethod]
    [DynamicData(nameof(RootsAndWays))]
    public async Task Prepare_DirectoryBelowALinkedRootIsALinkSinceTheScan_TouchesNothing(bool isJunction, bool inParallel)
    {
        DiskItem file = Child(Child(await ScanLinkedRootAsync(isJunction), "a"), "one");
        Directory.Move(PathOf("real/a"), PathOf("moved"));
        File.WriteAllText(PathOf("out/one"), "not scanned");
        Directory.CreateSymbolicLink(PathOf("real/a"), PathOf("out"));

        Assert.IsNotNull(Do(file, DeletionMode.Delete, inParallel).Failure);
        Assert.IsNotNull(Do(file, DeletionMode.Empty, inParallel).Failure);

        Assert.AreEqual("not scanned", File.ReadAllText(PathOf("out/one")));
        Assert.IsTrue(File.Exists(PathOf("moved/one")));
    }

    private static DeletionOutcome Do(DiskItem item, DeletionMode mode, bool inParallel)
    {
        IDeletionFiles files = OperatingSystem.IsWindows() ? new WindowsDeletionFiles() : new UnixDeletionFiles();
        return new ItemDeleter(files, inParallel).Prepare(item, mode)();
    }

    private static DiskItem Child(DiskItem directory, string name) => ((DiskDirectory)directory).Children.Single(child => child.Name == name);

    private async Task<DiskDirectory> ScanLinkedRootAsync(bool isJunction)
    {
        if (isJunction)
        {
            DirectoryJunction.Create(PathOf("root"), PathOf("real"));
        }
        else
        {
            Directory.CreateSymbolicLink(PathOf("root"), "real");
        }

        DirectoryScanner scanner = new(new SystemScanFileSystem(), IncludeEverythingScanFilter.Instance, new ScanOptions());
        return Assert.IsInstanceOfType<DiskDirectory>((await scanner.ScanAsync([PathOf("root")], CancellationToken.None)).Root);
    }

    // The files left, as links are not gone through.
    private string FilesLeft()
    {
        EnumerationOptions withoutLinks = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        return string.Join(' ', Directory.EnumerateFiles(top, "*", withoutLinks)
            .Select(path => Path.GetRelativePath(top, path).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal));
    }

    private string PathOf(string path) => Path.GetFullPath(Path.Join(top, path));
}
