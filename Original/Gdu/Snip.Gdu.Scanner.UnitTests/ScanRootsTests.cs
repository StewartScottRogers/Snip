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

    [TestMethod]
    public void Resolve_LinkRoot_GivesItsTargetUnderTheLinksPath()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/work").AddFile("/work/real.txt", 100).AddDirectory("/work/d")
            .AddLink("/work/rel", "real.txt").AddLink("/work/chain", "rel").AddLink("/work/dl", "d");

        ScanRoots roots = ScanRoots.Resolve(["rel", "chain", "dl"], disk);

        Assert.IsNull(roots.Error);
        Assert.AreEqual(
            "/work/rel:/work/rel:RegularFile:100 /work/chain:/work/chain:RegularFile:100 /work/dl:/work/dl:Directory:0",
            string.Join(' ', roots.Entries.Select(entry => $"{entry.Name}:{entry.FullPath}:{entry.Kind}:{entry.ApparentSize}")));
    }

    /// <summary>Each as gdu 6.0.0 words it on Linux and Windows.</summary>
    [TestMethod]
    [DataRow("nowhere", "stat /work/l: no such file or directory", "CreateFile /work/l: The system cannot find the file specified.")]
    [DataRow("no/deeper", "stat /work/l: no such file or directory", "CreateFile /work/l: The system cannot find the path specified.")]
    [DataRow("real.txt/x", "stat /work/l: not a directory", "CreateFile /work/l: The system cannot find the path specified.")]
    [DataRow("/work/broken", "stat /work/l: no such file or directory", "CreateFile /work/l: The system cannot find the path specified.")]
    [DataRow("l", "stat /work/l: too many levels of symbolic links", "CreateFile /work/l: The name of the file cannot be resolved by the system.")]
    public void Resolve_BrokenLinkRoot_GivesGosStatText(string text, string expected, string expectedOnWindows)
    {
        foreach (bool windows in new[] { false, true })
        {
            InMemoryScanFileSystem disk = new InMemoryScanFileSystem(windows).AddDirectory("/work").AddFile("/work/real.txt", 100)
                .AddLink("/work/broken", "no/deeper").AddLink("/work/l", text);

            Assert.AreEqual(windows ? expectedOnWindows : expected, ScanRoots.Resolve(["l"], disk).Error);
        }
    }

    [TestMethod]
    public void Resolve_MissingRootBelowALink_LooksAtWhatTheLinkLeadsTo()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/work").AddFile("/work/real.txt", 100).AddDirectory("/work/d")
            .AddLink("/work/rel", "real.txt").AddLink("/work/dl", "d").AddLink("/work/broken", "nowhere");

        Assert.AreEqual("stat /work/dl/x: no such file or directory", ScanRoots.Resolve(["dl/x"], disk).Error);
        Assert.AreEqual("stat /work/rel/x: not a directory", ScanRoots.Resolve(["rel/x"], disk).Error);
        Assert.AreEqual("stat /work/broken/x: no such file or directory", ScanRoots.Resolve(["broken/x"], disk).Error);
    }

    // A listed socket is Other and a listed pipe or device a regular file; as a root each is a directory to gdu.
    [TestMethod]
    [DataRow(ScanEntryKind.RegularFile)]
    [DataRow(ScanEntryKind.Other)]
    public void Resolve_PipeSocketOrDeviceRoot_IsADirectoryAlsoThroughALink(ScanEntryKind listedAs)
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/work").AddPipeSocketOrDevice("/work/pipe", listedAs).AddLink("/work/link", "pipe");

        ScanRoots roots = ScanRoots.Resolve(["pipe", "link"], disk);

        Assert.AreEqual("/work/pipe:Directory /work/link:Directory", string.Join(' ', roots.Entries.Select(entry => $"{entry.FullPath}:{entry.Kind}")));
    }

    [TestMethod]
    public void Resolve_MissingRootBelowAPipe_IsNotBelowADirectory()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/work").AddPipeSocketOrDevice("/work/pipe").AddLink("/work/broken", "pipe/x");

        Assert.AreEqual("stat /work/pipe/x: not a directory", ScanRoots.Resolve(["pipe/x"], disk).Error);
        Assert.AreEqual("stat /work/broken: not a directory", ScanRoots.Resolve(["broken"], disk).Error);
    }

    [TestMethod]
    public void FollowedEntry_NoFileSystem_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => ScanRoots.FollowedEntry("/", null!));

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
