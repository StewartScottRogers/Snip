namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class ScanRootsTests
{
    [TestMethod]
    public void Resolve_OuterGivenFirst_NamesTheInnerAsNested()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/t").AddDirectory("/t/c");

        ScanRoots roots = ScanRoots.Resolve(["/t", "/t/c"], disk);

        Assert.AreEqual("directory /t/c is nested in /t, scanning both would count it twice", roots.Error);
        Assert.IsEmpty(roots.Entries);
    }

    [TestMethod]
    public void Resolve_SiblingsWithACommonPrefix_AreNotNested()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/t").AddDirectory("/tt");

        ScanRoots roots = ScanRoots.Resolve(["/t", "/tt", "/t/"], disk);

        Assert.IsNull(roots.Error);
        Assert.AreEqual("/t /tt", string.Join(' ', roots.Entries.Select(entry => entry.Name)));
    }

    [TestMethod]
    public void Resolve_MissingRootOffWindows_GivesGosStatText()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/work");

        ScanRoots roots = ScanRoots.Resolve(["nosuch"], disk);

        Assert.AreEqual("stat /work/nosuch: no such file or directory", roots.Error);
    }

    [TestMethod]
    public void Resolve_MissingRootOnWindows_GivesGosGetFileAttributesExText()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem(windows: true).AddDirectory("/work");

        Assert.AreEqual("GetFileAttributesEx /work/nosuch: The system cannot find the file specified.", ScanRoots.Resolve(["nosuch"], disk).Error);
        Assert.AreEqual("GetFileAttributesEx /work/nosuch/deeper: The system cannot find the path specified.", ScanRoots.Resolve(["nosuch/deeper"], disk).Error);
        Assert.AreEqual("GetFileAttributesEx /nosuch: The system cannot find the file specified.", ScanRoots.Resolve(["/nosuch"], disk).Error);
    }

    [TestMethod]
    public void Resolve_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ScanRoots.Resolve(null!, new InMemoryScanFileSystem()));
        Assert.ThrowsExactly<ArgumentNullException>(() => ScanRoots.Resolve(["/"], null!));
    }

    [TestMethod]
    public void IsNested_Paths_ComparesWholeNames()
    {
        Assert.IsTrue(ScanRoots.IsNested("/t/c", "/t", '/'));
        Assert.IsTrue(ScanRoots.IsNested("/t", "/", '/'));
        Assert.IsTrue(ScanRoots.IsNested(@"C:\t", @"C:\", '\\'));
        Assert.IsFalse(ScanRoots.IsNested("/tt", "/t", '/'));
        Assert.IsFalse(ScanRoots.IsNested("/t", "/t", '/'));
        Assert.IsFalse(ScanRoots.IsNested("/", "/", '/'));
        Assert.ThrowsExactly<ArgumentNullException>(() => ScanRoots.IsNested(null!, "/", '/'));
        Assert.ThrowsExactly<ArgumentNullException>(() => ScanRoots.IsNested("/", null!, '/'));
    }

    [TestMethod]
    public void Resolve_MissingRootBelowADriveRoot_LooksAtTheDriveRoot()
    {
        DriveDisk disk = new();

        ScanRoots roots = ScanRoots.Resolve([@"C:\nosuch"], disk);

        Assert.AreEqual(@"GetFileAttributesEx C:\nosuch: The system cannot find the file specified.", roots.Error);
        Assert.AreEqual(@"C:\", disk.LastLookedUp);
    }

    private sealed class DriveDisk : IScanFileSystem
    {
        public string LastLookedUp { get; private set; } = "";

        public bool IsWindows => true;

        public char DirectorySeparator => '\\';

        public string GetFullPath(string path) => path;

        public ScanEntry? GetEntry(string fullPath)
        {
            LastLookedUp = fullPath;
            return fullPath == @"C:\" ? new ScanEntry(fullPath, fullPath, ScanEntryKind.Directory, 0, 0, default) : null;
        }

        public ScanEntry? GetLinkTarget(string fullPath) => null;

        public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => [];

        public IReadOnlyList<string> GetMountPoints() => [];
    }
}
