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
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip).AddFile("/t/b.tar", Tar).AddFile("/t/c.TGZ", ArchiveBytes.Gzip(Tar)).AddFile("/t/d.tar.XZ", CompressedTars.Xz(Tar)).AddFile("/t/e.tbz2", CompressedTars.Bzip2).AddFile("/t/plain", 5);

        DiskDirectory root = await ScanAsync(disk, sequential);

        Assert.AreEqual("a.zip[d[f] e[]] b.tar[e[f] hard soft] c.TGZ[e[f] hard soft] d.tar.XZ[e[f] hard soft] e.tbz2[folder[big] hard soft up abs[p] C:[drive] \u001b[31m\n] plain", TextOf(root));
        Assert.AreEqual("ZTTTT ", string.Concat(root.Children.Select(child => child.Flag)));
        Assert.AreEqual(1 + 4 + 5 + 5 + 5 + 11 + 1, root.ItemCount);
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
    public async Task ScanAsync_StoppedByTheUserWhileAnArchiveIsRead_KeepsThatAndTheRestAsFiles()
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip).AddFile("/t/b.tar", Tar).AddFile("/t/c.zip", Zip);
        using CancellationTokenSource stopping = new();
        ScanOptions options = new()
        {
            BrowseArchives = true,
            Sequential = true,
            OpenArchive = path =>
            {
                Assert.AreNotEqual("/t/c.zip", path);
                if (path == "/t/b.tar")
                {
                    stopping.Cancel();
                }

                return disk.OpenFile(path);
            },
        };

        ScanOutcome outcome = await new DirectoryScanner(disk, new StoppableFilter(stopping.Token), options).ScanAsync(["/t"], CancellationToken.None);

        Assert.AreEqual("a.zip[d[f] e[]] b.tar c.zip", TextOf((DiskDirectory)outcome.Root!));
    }

    [TestMethod]
    public async Task ScanAsync_CancelledButNotStoppedByTheUser_Throws()
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip);
        using CancellationTokenSource cancelling = new();
        ScanOptions options = new()
        {
            BrowseArchives = true,
            OpenArchive = path =>
            {
                cancelling.Cancel();
                return disk.OpenFile(path);
            },
        };

        await Assert.ThrowsAsync<OperationCanceledException>(() => new DirectoryScanner(disk, new IncludeEverythingScanFilter(), options).ScanAsync(["/t"], cancelling.Token));
    }

    /// <summary>As measured: 0 bytes, where a directory outside an archive that cannot be read counts 512.</summary>
    [TestMethod]
    public async Task ReplaceWithNewScan_DirectoryInAnArchiveThatIsNotOnTheDisk_HasNoSize()
    {
        InMemoryScanFileSystem disk = NewDisk().AddFile("/t/a.zip", Zip);
        DiskDirectory root = await ScanAsync(disk);
        DiskDirectory archive = (DiskDirectory)root.Children[0];
        DiskItem directory = archive.Children[0];
        ScanOutcome again = await new DirectoryScanner(disk, new IncludeEverythingScanFilter(), new ScanOptions()).ScanAsDirectoriesAsync([directory.FullPath], CancellationToken.None);

        archive.ReplaceWithNewScan(directory, again.Root!, filteringFiles: false);

        Assert.AreEqual((0L, 1L), (again.Root!.ApparentSize, again.Root.ItemCount));
    }

    [TestMethod]
    public async Task ReplaceWithNewScan_ItemInAnArchiveThatIsOnTheDiskByThen_KeepsWhatWasFound()
    {
        DiskDirectory root = await ScanAsync(NewDisk().AddFile("/t/a.zip", Zip));
        DiskDirectory archive = (DiskDirectory)root.Children[0];
        InMemoryScanFileSystem later = NewDisk().AddFile("/t/real/x", 5);
        ScanOutcome real = await new DirectoryScanner(later, new IncludeEverythingScanFilter(), new ScanOptions()).ScanAsDirectoriesAsync(["/t/real"], CancellationToken.None);
        DiskDirectory directory = (DiskDirectory)real.Root!;
        DiskItem file = (await ScanAsync(NewDisk().AddFile("/t/plain", 7))).Children[0];

        archive.ReplaceWithNewScan(archive.Children[0], directory, filteringFiles: false);
        Assert.AreEqual((5L, 2L), (directory.ApparentSize, directory.ItemCount));

        archive.ReplaceWithNewScan(directory, file, filteringFiles: false);
        Assert.AreEqual((7L, 1L), (file.ApparentSize, file.ItemCount));
    }

    [TestMethod]
    public async Task LiesInArchive_EveryItemBelowTheArchive_AndNotTheArchive()
    {
        DiskDirectory root = await ScanAsync(NewDisk().AddFile("/t/a.zip", Zip).AddFile("/t/plain", 5));
        DiskDirectory archive = (DiskDirectory)root.Children[0];
        DiskDirectory inside = (DiskDirectory)archive.Children[0];

        Assert.IsFalse(root.IsOfArchive || root.LiesInArchive || root.Children[1].LiesInArchive || archive.LiesInArchive);
        Assert.IsTrue(archive.IsOfArchive && inside.IsOfArchive && inside.LiesInArchive && inside.Children[0].LiesInArchive);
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

    [TestMethod]
    public async Task ScanAsync_ArchiveOnDiskNamingFilesOutsideIt_WritesNothing()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-archive-").FullName;
        try
        {
            string inner = Directory.CreateDirectory(Path.Combine(directory, "1", "2")).FullName;
            await File.WriteAllBytesAsync(Path.Combine(inner, "a.tbz2"), CompressedTars.Bzip2);
            await File.WriteAllBytesAsync(Path.Combine(inner, "b.txz"), CompressedTars.Xz(ArchiveBytes.Join(ArchiveBytes.TarFile("../../up", new byte[3]), ArchiveBytes.TarEnd)));

            ScanOutcome outcome = await new DirectoryScanner(new SystemScanFileSystem(), new IncludeEverythingScanFilter(), new ScanOptions { BrowseArchives = true }).ScanAsync([inner], CancellationToken.None);

            string listing = TextOf((DiskDirectory)outcome.Root!);
            StringAssert.StartsWith(listing, "a.tbz2[folder[big] hard soft up abs[p] ");
            StringAssert.EndsWith(listing, " b.txz[up]");
            Assert.HasCount(4, Directory.GetFileSystemEntries(directory, "*", SearchOption.AllDirectories));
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

    private sealed class StoppableFilter(CancellationToken stopped) : IScanFilter
    {
        public CancellationToken Stopped => stopped;

        public bool IncludesDirectory(ScanEntry directory) => true;

        public bool IncludesFile(ScanEntry file) => true;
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
