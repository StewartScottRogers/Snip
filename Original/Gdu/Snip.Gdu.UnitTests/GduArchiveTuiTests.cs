using System.Formats.Tar;
using System.IO.Compression;
using Snip.Command.Abstractions;
using Snip.Gdu.Scanner;

namespace Snip.Gdu;

/// <summary>
/// <c>snip disk --archive-browsing</c> in the terminal UI on real files: <c>root/a.zip</c> and <c>root/b.tar.gz</c>, each holding
/// <c>inside/deep</c> and <c>../plain</c>, and <c>root/plain</c>, which really is there.
/// </summary>
/// <remarks>
/// The rows are plain, a.zip, b.tar.gz on every file system: there is no directory, and the sizes differ by more than a block of 64 KiB.
/// Keys that act on a row are typed only while the row they are for is selected.
/// </remarks>
[TestClass]
public sealed class GduArchiveTuiTests : IDisposable
{
    // As much of gdu's "Deletion is not supported in archives" as fits a line of the box.
    private const string Refusal = "Deletion is not supported";

    private const int PlainSize = 300_000;
    private const int EntrySize = 50_000;

    private readonly TemporaryDirectory _directory = new();
    private GduTestMachine _machine = new() { OutputIsTerminal = true };

    public GduArchiveTuiTests()
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(PathOf("plain"), new string('x', PlainSize));
        using (ZipArchive zip = new(File.Create(PathOf("a.zip")), ZipArchiveMode.Create))
        {
            foreach (string name in (string[])["inside/deep", "../plain"])
            {
                using Stream content = zip.CreateEntry(name, CompressionLevel.NoCompression).Open();
                content.Write(new byte[EntrySize]);
            }
        }

        using GZipStream gzip = new(File.Create(PathOf("b.tar.gz")), CompressionLevel.Optimal);
        using TarWriter tar = new(gzip);
        foreach (string name in (string[])["inside/deep", "../plain"])
        {
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(new byte[EntrySize]) });
        }
    }

    private string Root => _directory["root"];

    private string DatabasePath => _directory["x.sqlite"];

    public void Dispose() => _directory.Dispose();

    [TestMethod]
    [DataRow("a.zip", "gj")]
    [DataRow("b.tar.gz", "G")]
    public void Run_Archive_OpensAsADirectoryAndSoDoesOneInIt(string archive, string keysToIt)
    {
        string written = Show([new(archive, keysToIt), new(archive, "l", "/" + archive), new("inside", "nj"), new("inside", "\r", "/inside"), new("deep", "q")], "--archive-browsing", Root);

        Assert.Contains("/" + archive, written);
        Assert.Contains("deep", written);
    }

    [TestMethod]
    [DataRow(4096, 0)]
    [DataRow(4096, 4096)]
    [DataRow(65536, 0)]
    [DataRow(65536, 65536)]
    public void Run_DiskWithOtherBlocks_ListsTheRowsInTheOrderTheKeysAreFor(int blockSize, int directoryUsage)
    {
        ShowOn(new BlockCountingDisk(blockSize, directoryUsage), [new("a.zip", "j", "plain"), new("a.zip", "j", "/a.zip"), new("a.zip", "q", "/b.tar.gz")], "--archive-browsing", Root);
    }

    [TestMethod]
    public void Run_WithoutTheOption_KeepsArchivesFiles()
    {
        string written = Show([new("a.zip", "gj"), new("a.zip", "lq", "a.zip")], Root);

        Assert.DoesNotContain("/a.zip", written);
        Assert.DoesNotContain("inside", written);
    }

    [TestMethod]
    [DataRow("d", false)]
    [DataRow("e", false)]
    [DataRow("d", true)]
    [DataRow("e", true)]
    public void Run_DeleteOrEmptyInAnArchive_IsRefusedAndTouchesNothing(string key, bool isStored)
    {
        string[] options = isStored ? ["--db", DatabasePath, "--archive-browsing"] : ["--archive-browsing"];
        if (isStored)
        {
            Show([new("a.zip", "q")], [.. options, Root]);
            options = ["--db", DatabasePath, "-r"];
        }

        string before = Snapshot();
        string written = Show([new("a.zip", "gj"), new("a.zip", "l", "/a.zip"), new("inside", "nG"), new("inside", key, "plain"), new(Refusal, "l\rq")], [.. options, Root]);

        Assert.Contains(Refusal, written);
        Assert.AreEqual(before, Snapshot());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_DeleteAnArchiveListedFromTheDatabase_DeletesTheFileOnlyWhenItIsAsStored(bool isChanged)
    {
        Show([new("a.zip", "q")], "--db", DatabasePath, "--archive-browsing", Root);
        if (isChanged)
        {
            File.WriteAllText(PathOf("a.zip"), "something else by now");
        }

        Show([new("a.zip", "gj"), new("a.zip", "dl\r" + (isChanged ? string.Empty : "q\r"), "/a.zip"), new("Can't", "\rq")], "--db", DatabasePath, "-r", Root);

        Assert.AreEqual(isChanged, File.Exists(PathOf("a.zip")));
        Assert.IsTrue(File.Exists(PathOf("b.tar.gz")));
        Assert.AreEqual(PlainSize, new FileInfo(PathOf("plain")).Length);
    }

    private string Show(ScriptedStep[] steps, params string[] arguments) => ShowOn(new SystemScanFileSystem(), steps, arguments);

    private string ShowOn(IScanFileSystem disk, ScriptedStep[] steps, params string[] arguments)
    {
        _machine = new GduTestMachine { OutputIsTerminal = true };
        (_machine.Terminal.WaitsFor, _machine.Terminal.Keys, _machine.Terminal.OnRow) = steps[0];
        foreach (ScriptedStep step in steps[1..])
        {
            _machine.Terminal.LaterSteps.Enqueue(step);
        }

        using CancellationTokenSource deadline = new(TimeSpan.FromSeconds(30));
        using StringWriter error = new();
        GduCommand command = new(_machine.Environment() with { ScanFiles = disk, OpenArchive = ScanOptions.OpenOnDisk });
        Assert.AreEqual(0, command.Run(new SnipInvocation(arguments, TextReader.Null, TextWriter.Null, error, deadline.Token)), error.ToString());
        return _machine.Terminal.Written;
    }

    private string Snapshot() => string.Join('\n', Directory.EnumerateFileSystemEntries(_directory.Path, "*", SearchOption.AllDirectories)
        .Select(path => File.Exists(path) ? $"{path} {File.GetLastWriteTimeUtc(path):O} {Convert.ToHexString(File.ReadAllBytes(path))}" : path)
        .Order(StringComparer.Ordinal));

    private string PathOf(string name) => Path.Join(Path.GetFullPath(Root), name);
}
