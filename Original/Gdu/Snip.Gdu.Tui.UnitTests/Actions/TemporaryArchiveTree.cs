using System.IO.Compression;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions;

/// <summary>
/// A temporary directory whose <c>root/a.zip</c> holds entries named after files that are really there: <c>../plain</c>,
/// <c>../../out/precious</c>, <c>d/x</c> and the absolute path of <c>out/precious</c>. Beside it are <c>root/plain</c>, <c>root/d/x</c>,
/// <c>plain</c> and <c>out/precious</c>. Disposing it deletes it.
/// </summary>
internal sealed class TemporaryArchiveTree : IDisposable
{
    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-archive-ui-").FullName;

    public TemporaryArchiveTree()
    {
        foreach (string file in (string[])["root/plain", "root/d/x", "plain", "out/precious"])
        {
            Write(file, "the real " + file);
        }

        using FileStream bytes = File.Create(Archive);
        using ZipArchive zip = new(bytes, ZipArchiveMode.Create);
        foreach (string path in (string[])["../plain", "../../out/precious", "d/x", "d/deeper/y", PathOf("out/precious"), "in.zip"])
        {
            using Stream content = zip.CreateEntry(path).Open();
            content.Write(new byte[path.Length]);
        }
    }

    public string Archive => PathOf("root/a.zip");

    public string PathOf(string name) => Path.GetFullPath(Path.Join(top, name));

    public void Write(string name, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(name))!);
        File.WriteAllText(PathOf(name), text);
    }

    /// <summary>Puts a real directory in the archive's place that holds files at the paths of the archive's entries.</summary>
    public void ReplaceArchiveWithADirectory()
    {
        File.Delete(Archive);
        foreach (string file in (string[])["plain", "out/precious", "d/x", "d/deeper/y", "in.zip"])
        {
            Write("root/a.zip/" + file, "real by now");
        }
    }

    /// <summary>Scans <c>root</c> as <c>--archive-browsing</c> does.</summary>
    public DiskDirectory Scan() => (DiskDirectory)Scan(IncludeEverythingScanFilter.Instance, [PathOf("root")]).Root!;

    public static ScanOutcome Scan(IScanFilter filter, IReadOnlyList<string> paths) =>
        new DirectoryScanner(new SystemScanFileSystem(), filter, new ScanOptions { BrowseArchives = true })
            .ScanAsDirectoriesAsync(paths, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>Every directory, and every file with its bytes and time.</summary>
    public string Snapshot() => string.Join('\n', new DirectoryInfo(top).EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
        .Select(entry => entry is FileInfo ? $"{entry.FullName} {File.GetLastWriteTimeUtc(entry.FullName):O} {Convert.ToHexString(File.ReadAllBytes(entry.FullName))}" : entry.FullName)
        .Order(StringComparer.Ordinal));

    public void Dispose() => Directory.Delete(top, recursive: true);
}
