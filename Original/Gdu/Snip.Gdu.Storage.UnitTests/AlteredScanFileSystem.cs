using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage;

/// <summary>The real disk, but for what a test says is at a path: a named pipe on any system, or a link that needs no right to make.</summary>
internal sealed class AlteredScanFileSystem : IScanFileSystem
{
    private readonly SystemScanFileSystem _disk = new();

    /// <summary>Gives what is to be seen, from what is there.</summary>
    public Func<ScanEntry?, ScanEntry?> See { get; set; } = entry => entry;

    /// <summary>The text of the link at any path given to it, or null.</summary>
    public Func<string, string?> LinkText { get; init; } = _ => null;

    public bool IsWindows { get; init; } = OperatingSystem.IsWindows();

    public char DirectorySeparator => _disk.DirectorySeparator;

    /// <summary>What a named pipe, socket or device is seen as.</summary>
    public static ScanEntry PipeAt(string path) =>
        new(Path.GetFileName(path), path, ScanEntryKind.RegularFile, 0, 0, DateTimeOffset.UnixEpoch) { Inode = 7, IsPipeSocketOrDevice = true };

    public string GetFullPath(string path) => _disk.GetFullPath(path);

    public ScanEntry? GetEntry(string fullPath) => See(_disk.GetEntry(fullPath));

    public ScanEntry? GetLinkTarget(string fullPath) => null;

    public string? ReadLinkText(string fullPath) => LinkText(fullPath);

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => _disk.ReadDirectory(fullPath);

    public IReadOnlyList<string> GetMountPoints() => _disk.GetMountPoints();
}
