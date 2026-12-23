using System.IO.Compression;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>
/// The real directories, links and files of Linux and macOS, read as <c>snip disk</c> reads them, with names of any bytes.
/// Coverage is measured on Windows, where these do not run; CI runs them on Linux and macOS.
/// </summary>
[TestClass]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class LibcDirectoryReaderTests : IDisposable
{
    private readonly RawNameDirectory _directory = new();

    public TestContext TestContext { get; set; } = null!;

    public void Dispose() => _directory.Dispose();

    [TestMethod]
    public async Task ScanAsync_ValidNameBesideOneThatIsNotUtf8_ListsBothWithTheirSizesInTheTotal()
    {
        _directory.AddFile("good", 5);
        _directory.AddFile("bad\uDCFF", 5000);

        ScanOutcome outcome = await ScanAsync(new ScanOptions());

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.IsEmpty(outcome.Warnings);
        Assert.AreEqual("bad\uDCFF:5000 good:5", Describe(root));
        Assert.AreEqual((5005L, 3L), (root.ApparentSize, root.ItemCount));
        Assert.AreEqual(root.Children.Sum(child => child.DiskUsage) + new SystemScanFileSystem().GetEntry(_directory.FullPath)!.DiskUsage, root.DiskUsage);
    }

    [TestMethod]
    public async Task ScanAsync_NamesThatDotNetReadsAsOne_StayApart()
    {
        _directory.AddFile("x\uFFFD", 1);
        _directory.AddFile("x\uDCFE", 2);
        _directory.AddFile("x\uDCFF", 3);
        _directory.AddDirectory("d\uFFFD");
        _directory.AddFile("d\uFFFD/other", 4);
        _directory.AddDirectory("d\uDCFF");
        _directory.AddFile("d\uDCFF/inner", 5);
        _directory.AddLink("l", "x\uDCFE");

        ScanOutcome outcome = await ScanAsync(new ScanOptions { FollowSymlinks = true });

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.IsEmpty(outcome.Warnings);
        Assert.AreEqual("l:2 x\uFFFD:1 x\uDCFE:2 x\uDCFF:3 d\uFFFD:4 d\uDCFF:5", Describe(root));
        Assert.AreEqual("other inner", string.Join(' ', root.Children.OfType<DiskDirectory>().Select(child => child.Children.Single().Name)));
        Assert.AreEqual("x\uDCFE", ((DiskFile)root.Children[0]).SymlinkTarget);
    }

    [TestMethod]
    public async Task ScanAsync_ControlCharactersLongNamesAndLoops_ListsEachOnce()
    {
        string longest = new('L', 255);
        foreach (string name in new[] { "new\nline", "esc\u001B[31m", "-rf", " ", "...", longest })
        {
            _directory.AddFile(name, 1);
        }

        _directory.AddLink("loop", ".");
        _directory.AddLink("self", "self");

        ScanOutcome outcome = await ScanAsync(new ScanOptions());

        Assert.IsEmpty(outcome.Warnings);
        Assert.AreEqual($" :1 -rf:1 ...:1 {longest}:1 esc\u001B[31m:1 loop:1 new\nline:1 self:4", Describe((DiskDirectory)outcome.Root!));
        Assert.IsTrue(((DiskDirectory)outcome.Root!).Children.All(child => child is DiskFile));
    }

    [TestMethod]
    public async Task ScanAsync_ArchiveWhoseNameIsNotUtf8_IsBrowsedNotTheOneBesideIt()
    {
        _directory.AddFile("a\uDCFF.zip", ZipOf("wanted"));
        _directory.AddFile("a\uFFFD.zip", ZipOf("beside"));

        ScanOutcome outcome = await ScanAsync(new ScanOptions { BrowseArchives = true });

        Assert.AreEqual("a\uDCFF.zip/wanted a\uFFFD.zip/beside", string.Join(' ', ((DiskDirectory)outcome.Root!).Children.Cast<DiskDirectory>().Select(archive => $"{archive.Name}/{archive.Children.Single().Name}").Order(StringComparer.Ordinal)));
        Assert.ThrowsExactly<IOException>(() => ScanOptions.OpenOnDisk(_directory.PathOf("none\uDCFF")));
    }

    [TestMethod]
    public void ReadDirectory_NotADirectoryOrNotThereOrPathTooLong_GivesTheSystemsReason()
    {
        _directory.AddFile("f", 1);

        Assert.AreEqual("not a directory", ReasonFor(_directory.PathOf("f")));
        Assert.AreEqual("no such file or directory", ReasonFor(_directory.PathOf("none\uDCFF")));
        Assert.AreEqual("file name too long", ReasonFor(_directory.PathOf(new string('n', 300))));
    }

    [TestMethod]
    public void ReadLinkText_TextLongerThanTheFirstBuffer_IsWhole()
    {
        string text = string.Concat(Enumerable.Repeat("0123456789", 90)) + "\uDCFF";
        _directory.AddLink("long", text);
        _directory.AddLink("exact", text[..256]);
        SystemScanFileSystem disk = new();

        Assert.AreEqual(text, disk.ReadLinkText(_directory.PathOf("long")));
        Assert.AreEqual(text[..256], disk.ReadLinkText(_directory.PathOf("exact")));
        Assert.IsNull(disk.ReadLinkText(_directory.FullPath));
        Assert.AreEqual(901, disk.GetEntry(_directory.PathOf("long"))!.ApparentSize);
    }

    [TestMethod]
    public async Task ReadDirectory_WhileEntriesComeAndGo_NeverLosesTheOneThatStays()
    {
        _directory.AddFile("stays", 1);
        using CancellationTokenSource stop = new();
        Task changing = Task.Run(() => ComeAndGo(stop.Token), TestContext.CancellationToken);

        for (int count = 0; count < 300; count++)
        {
            Assert.IsTrue(new SystemScanFileSystem().ReadDirectory(_directory.FullPath).Any(entry => entry is { Name: "stays", ApparentSize: 1 }));
        }

        await stop.CancelAsync();
        await changing;
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    public void ReadDirectory_ManyTimes_LeavesNoDirectoryOpen()
    {
        _directory.AddFile("f", 1);
        SystemScanFileSystem disk = new();

        for (int count = 0; count < 500; count++)
        {
            disk.ReadDirectory(_directory.FullPath);
            Assert.ThrowsExactly<DirectoryReadException>(() => disk.ReadDirectory(_directory.PathOf("f")));
        }

        Assert.IsFalse(Directory.EnumerateFileSystemEntries("/proc/self/fd").Any(descriptor => new FileInfo(descriptor).LinkTarget == _directory.FullPath));
    }

    private void ComeAndGo(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            for (int index = 0; index < 20; index++)
            {
                File.WriteAllText(_directory.PathOf($"goes{index}"), "x");
            }

            for (int index = 0; index < 20; index++)
            {
                File.Delete(_directory.PathOf($"goes{index}"));
            }
        }
    }

    private static byte[] ZipOf(string entry)
    {
        using MemoryStream bytes = new();
        using (ZipArchive zip = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            zip.CreateEntry(entry);
        }

        return bytes.ToArray();
    }

    private Task<ScanOutcome> ScanAsync(ScanOptions options) =>
        new DirectoryScanner(new SystemScanFileSystem(), IncludeEverythingScanFilter.Instance, options).ScanAsync([_directory.FullPath], TestContext.CancellationToken);

    private static string ReasonFor(string path) =>
        Assert.ThrowsExactly<DirectoryReadException>(() => new SystemScanFileSystem().ReadDirectory(path)).Message;

    private static string Describe(DiskDirectory directory) =>
        string.Join(' ', directory.Children.Select(child => $"{child.Name}:{child.ApparentSize}"));
}
