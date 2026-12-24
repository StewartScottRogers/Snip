using Snip.Gdu.Scanner;

namespace Snip.Gdu;

/// <summary>The real disk for the tests of <see cref="GduOutputFile"/>, but for what a test says is at one path: a pipe on any system, or a link that needs no right to make.</summary>
/// <param name="path">The path.</param>
internal sealed class OutputFileDisk(string path) : IScanFileSystem
{
    private readonly SystemScanFileSystem _disk = new();

    /// <summary>What is seen at the path, from what is there.</summary>
    public Func<ScanEntry?, ScanEntry?> See { get; set; } = entry => entry;

    /// <summary>The text of the link at any path given to it, or null.</summary>
    public Func<string, string?> LinkText { get; init; } = _ => null;

    /// <summary>What a link at the path leads to.</summary>
    public ScanEntry? LinkTarget { get; init; }

    public bool IsWindows { get; init; } = OperatingSystem.IsWindows();

    public char DirectorySeparator => _disk.DirectorySeparator;

    /// <summary>An entry of a kind, as a glibc or macOS system would describe it.</summary>
    public static ScanEntry Entry(ScanEntryKind kind) => new("x", "/x", kind, 0, 0, DateTimeOffset.UnixEpoch) { Inode = 7 };

    public string GetFullPath(string path) => _disk.GetFullPath(path);

    public ScanEntry? GetEntry(string fullPath) => fullPath == path ? See(_disk.GetEntry(fullPath)) : _disk.GetEntry(fullPath);

    public ScanEntry? GetLinkTarget(string fullPath) => LinkTarget;

    public string? ReadLinkText(string fullPath) => LinkText(fullPath);

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => _disk.ReadDirectory(fullPath);

    public IReadOnlyList<string> GetMountPoints() => _disk.GetMountPoints();
}
