namespace Snip.Gdu.Scanner.Archives;

/// <summary>The scan with <see cref="ScanOptions.BrowseArchives"/>, on archives in memory and in a temporary directory.</summary>
[TestClass]
public sealed class ArchiveBrowserTests
{
    private static readonly byte[] Zip = ArchiveBytes.Zip(ArchiveBytes.ZipEntry("d/f", 100, 60), ArchiveBytes.ZipEntry("e/"), ArchiveBytes.ZipEntry("../"), ArchiveBytes.ZipEntry(".."));

    private static readonly byte[] Tar = ArchiveBytes.Join(
        ArchiveBytes.TarHeader("./", type: '5'),
        ArchiveBytes.TarHeader("e/", type: '5'),
        ArchiveBytes.TarFile("e/f", new byte[70]),
        ArchiveBytes.TarHeader("hard", type: '1'),
        ArchiveBytes.TarHeader("soft", type: '2'),
        ArchiveBytes.TarHeader("pipe", type: '6'),
        ArchiveBytes.TarEnd);

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task ScanAsync_BrowsingArchives_ShowsWhatEachHolds(bool sequential)
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip).AddFile("/t/b.tar", Tar).AddFile("/t/c.TGZ", ArchiveBytes.Gzip(Tar)).AddFile("/t/plain", 5);

        DiskDirectory root = await ScanAsync(disk, sequential);

        Assert.AreEqual("a.zip[d[f] e[]] b.tar[e[f] hard soft] c.TGZ[e[f] hard soft] plain", TextOf(root));
        Assert.AreEqual("ZTT ", string.Concat(root.Children.Select(child => child.Flag)));
        Assert.AreEqual(1 + 4 + 5 + 5 + 1, root.ItemCount);
        Assert.AreEqual(root.Children.Sum(child => child.ApparentSize), root.ApparentSize);
        Assert.AreEqual(Zip.Length, root.Children[0].ApparentSize);
        Assert.AreEqual(ArchiveBytes.Modified, ((DiskDirectory)((DiskDirectory)root.Children[1]).Children[0]).ModificationTime);
        Assert.AreSame(root, root.Children[2].Parent);
    }

    [TestMethod]
    public async Task ScanAsync_NotBrowsingArchives_KeepsThemFiles()
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip).AddFile("/t/x.tar.xz", 9);

        ScanOutcome outcome = await new DirectoryScanner(disk, new IncludeEverythingScanFilter(), new ScanOptions()).ScanAsync(["/t"], CancellationToken.None);

        Assert.AreEqual("a.zip x.tar.xz", TextOf((DiskDirectory)outcome.Root!));
    }

    [TestMethod]
    public async Task ScanAsync_UnreadableArchive_StaysAFile()
    {
        InMemoryScanFileSystem disk = NewDisk()
            .AddFile("/t/bad.zip", new byte[50])
            .AddFile("/t/cut.tgz", ArchiveBytes.Gzip(Tar)[..^20])
            .AddFile("/t/empty.tar", 0)
            .AddFile("/t/empty.tgz", 0)
            .AddFile("/t/gone.zip", 50)
            .AddFile("/t/pipe.zip", 50, kind: ScanEntryKind.Other);

        DiskDirectory root = await ScanAsync(disk);

        Assert.AreEqual("bad.zip cut.tgz empty.tar[] empty.tgz gone.zip pipe.zip", TextOf(root));
    }

    [TestMethod]
    [DataRow("/t/x.tar.bz2")]
    [DataRow("/t/x.txz")]
    public async Task ScanAsync_ArchiveNotYetReadable_SaysWhich(string path)
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile(path, 9);

        ArchiveNotYetReadableException failure = await Assert.ThrowsExactlyAsync<ArchiveNotYetReadableException>(() => ScanAsync(disk));

        Assert.AreEqual(path, failure.ArchivePath);
        Assert.AreEqual($"cannot browse '{path}': tar archives compressed with bzip2 or xz are not yet ported from gdu", failure.Message);
    }

    [TestMethod]
    public async Task ScanAsync_ArchiveGivenAsTheRoot_StaysAFile()
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip);

        ScanOutcome outcome = await new DirectoryScanner(disk, new IncludeEverythingScanFilter(), new ScanOptions { BrowseArchives = true, OpenArchive = disk.OpenFile }).ScanAsync(["/t/a.zip"], CancellationToken.None);

        Assert.IsInstanceOfType<DiskFile>(outcome.Root);
    }

    [TestMethod]
    [DataRow("a.zip", ArchiveKind.Zip)]
    [DataRow("b.tar", ArchiveKind.Tar)]
    public void TryBrowse_MoreEntriesThanAllowed_IsNull(string name, object kind)
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip).AddFile("/t/b.tar", Tar);
        ArchiveBrowser browser = new(disk, disk.OpenFile, 1, new ArchiveLimits { Entries = 2 });

        DiskDirectory? browsed = browser.TryBrowse(new DiskFile(name, disk.GetEntry("/t/" + name)!), (ArchiveKind)kind, CancellationToken.None);

        Assert.IsNull(browsed);
    }

    [TestMethod]
    [DataRow("a.zip", ArchiveKind.Zip)]
    [DataRow("b.tar", ArchiveKind.Tar)]
    public void TryBrowse_Stopped_Throws(string name, object kind)
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip).AddFile("/t/b.tar", Tar);
        ArchiveBrowser browser = new(disk, disk.OpenFile, 1, new ArchiveLimits());
        DiskFile file = new(name, disk.GetEntry("/t/" + name)!);

        Assert.ThrowsExactly<OperationCanceledException>(() => browser.TryBrowse(file, (ArchiveKind)kind, new CancellationToken(canceled: true)));
    }

    [TestMethod]
    public void TryBrowse_AnyByteChangedOrCutOff_BrowsesOrIsNull()
    {
        foreach ((byte[] whole, ArchiveKind kind) in new[] { (Zip, ArchiveKind.Zip), (Tar, ArchiveKind.Tar), (ArchiveBytes.Gzip(Tar), ArchiveKind.GzipTar) })
        {
            for (int index = 0; index < whole.Length; index++)
            {
                byte[] changed = [.. whole];
                changed[index] ^= 0xff;

                Browse(changed, kind);
                Browse(whole[..index], kind);
            }
        }
    }

    [TestMethod]
    public async Task ScanAsync_ArchiveOnDisk_IsOpenedWhereItLies()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-archive-").FullName;
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(directory, "a.zip"), Zip);

            ScanOutcome outcome = await new DirectoryScanner(new SystemScanFileSystem(), new IncludeEverythingScanFilter(), new ScanOptions { BrowseArchives = true }).ScanAsync([directory], CancellationToken.None);

            Assert.AreEqual("a.zip[d[f] e[]]", TextOf((DiskDirectory)outcome.Root!));
            Assert.HasCount(1, Directory.GetFileSystemEntries(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // Any exception but the ones that keep an archive a file fails the test.
    private static void Browse(byte[] bytes, ArchiveKind kind)
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a", bytes);
        new ArchiveBrowser(disk, disk.OpenFile, 1, new ArchiveLimits()).TryBrowse(new DiskFile("a", disk.GetEntry("/t/a")!), kind, CancellationToken.None);
    }

    private static InMemoryScanFileSystem NewDisk() => new InMemoryScanFileSystem().AddDirectory("/t");

    private static async Task<DiskDirectory> ScanAsync(InMemoryScanFileSystem disk, bool sequential = false)
    {
        ScanOptions options = new() { BrowseArchives = true, OpenArchive = disk.OpenFile, Sequential = sequential };
        ScanOutcome outcome = await new DirectoryScanner(disk, new IncludeEverythingScanFilter(), options).ScanAsync(["/t"], CancellationToken.None);
        return (DiskDirectory)outcome.Root!;
    }

    private static string TextOf(DiskDirectory directory) =>
        string.Join(' ', directory.Children.Select(child => child is DiskDirectory inner ? $"{child.Name}[{TextOf(inner)}]" : child.Name));
}
