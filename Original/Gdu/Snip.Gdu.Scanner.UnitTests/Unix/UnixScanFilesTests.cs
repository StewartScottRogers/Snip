namespace Snip.Gdu.Scanner.Unix;

/// <summary>How the entries Linux and macOS tell of become scan entries, through <see cref="SystemScanFileSystem"/> and fakes, on every system.</summary>
[TestClass]
public sealed class UnixScanFilesTests
{
    private static readonly UnixFileStatus File = new(70, 23, 2, 5000, 16) { Mode = 0x81A4, ModificationSeconds = 1_700_000_000, ModificationNanoseconds = 123_456_789 };
    private static readonly UnixFileStatus Folder = new(70, 24, 3, 4096, 8) { Mode = 0x41ED };

    private readonly FakeUnixDirectoryReader _directories = new();
    private readonly FakeUnixFileStatusReader _statuses = new();

    private SystemScanFileSystem Disk => new(windows: false, _statuses, _directories);

    [TestMethod]
    public void ReadDirectory_NamesThatAreNotUtf8_ListsEachUnderItsOwnPath()
    {
        _directories.Listings["/t"] = new UnixDirectoryListing(
            [new("good", 0x8000, File), new("bad\uDCFF", 0x8000, File), new("bad\uFFFD", 0x4000, Folder)],
            null);

        IReadOnlyList<ScanEntry> entries = Disk.ReadDirectory("/t");

        Assert.AreEqual("/t/good:5000:8192 /t/bad\uDCFF:5000:8192 /t/bad\uFFFD:0:4096", string.Join(' ', entries.Select(entry => $"{entry.FullPath}:{entry.ApparentSize}:{entry.DiskUsage}")));
        ScanEntry bad = entries[1];
        Assert.AreEqual(("bad\uDCFF", ScanEntryKind.RegularFile, 70UL, 23UL, 2L), (bad.Name, bad.Kind, bad.Device!.Value, bad.Inode!.Value, bad.LinkCount));
        Assert.AreEqual(DateTimeOffset.FromUnixTimeSeconds(1_700_000_000).AddTicks(1_234_567), bad.ModificationTime);
        Assert.AreEqual(ScanEntryKind.Directory, entries[2].Kind);
    }

    [TestMethod]
    public void ReadDirectory_TheRoot_JoinsNamesToItWithOneSeparator()
    {
        _directories.Listings["/"] = new UnixDirectoryListing([new("etc", 0x4000, Folder)], null);

        Assert.AreEqual("/etc", Disk.ReadDirectory("/").Single().FullPath);
    }

    [TestMethod]
    public void ReadDirectory_EntryTheSystemRefuses_KeepsItsTypeAndTheReason()
    {
        _directories.Listings["/t"] = new UnixDirectoryListing([new("sub", 0x4000, null, "permission denied"), new("f", 0, null, "permission denied")], null);

        IReadOnlyList<ScanEntry> entries = Disk.ReadDirectory("/t");

        Assert.AreEqual("sub:Directory:0:0:permission denied f:RegularFile:0:0:permission denied", string.Join(' ', entries.Select(entry => $"{entry.Name}:{entry.Kind}:{entry.ApparentSize}:{entry.DiskUsage}:{entry.StatusRefusal}")));
        Assert.IsNull(entries[0].Inode);
    }

    [TestMethod]
    public void ReadDirectory_FailureOnTheWay_ThrowsTheReasonWithWhatWasRead()
    {
        _directories.Listings["/t"] = new UnixDirectoryListing([new("f", 0x8000, File)], "input/output error");

        DirectoryReadException failure = Assert.ThrowsExactly<DirectoryReadException>(() => Disk.ReadDirectory("/t"));

        Assert.AreEqual("input/output error", failure.Message);
        Assert.AreEqual("f", failure.EntriesRead.Single().Name);
    }

    [TestMethod]
    public void GetEntry_PathsWithNamesThatAreNotUtf8_ReadsEachOrNothing()
    {
        _statuses.Add("/", Folder).Add("/t/bad\uDCFF", File);

        Assert.AreEqual("/", Disk.GetEntry("/")!.Name);
        Assert.AreEqual("bad\uDCFF", Disk.GetEntry("/t/bad\uDCFF")!.Name);
        Assert.IsNull(Disk.GetEntry("/t/bad\uFFFD"));
    }

    [TestMethod]
    public void GetEntry_NamedPipe_IsToldFromARegularFile()
    {
        _statuses.Add("/pipe", new UnixFileStatus(70, 25, 1, 0, 0) { Mode = 0x11A4 }).Add("/file", File);

        Assert.IsTrue(Disk.GetEntry("/pipe")!.IsPipeSocketOrDevice);
        Assert.IsFalse(Disk.GetEntry("/file")!.IsPipeSocketOrDevice);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void SystemScanFileSystem_OnlyOneReader_ReadsThroughSystemIo(bool hasStatuses)
    {
        SystemScanFileSystem disk = new(windows: false, hasStatuses ? _statuses : null, hasStatuses ? null : _directories);

        Assert.ThrowsExactly<DirectoryReadException>(() => disk.ReadDirectory(Path.Join(Path.GetTempPath(), $"snip-gdu-none-{Guid.NewGuid():N}")));
        Assert.IsNull(disk.ReadLinkText(Path.GetTempPath()));
    }

    [TestMethod]
    public void ReadLinkText_Link_IsWhatTheSystemTells()
    {
        _directories.Links["/t/l"] = "bad\uDCFF";

        Assert.AreEqual("bad\uDCFF", Disk.ReadLinkText("/t/l"));
        Assert.IsNull(Disk.ReadLinkText("/t/f"));
    }
}
