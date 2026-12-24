using Snip.Gdu.Scanner;

namespace Snip.Gdu;

/// <summary>This machine's disk, with the disk usage another file system would give its files and directories.</summary>
/// <param name="blockSize">The size of a block; a file takes as many as its bytes fill.</param>
/// <param name="directoryUsage">What a directory takes itself: nothing on APFS, a block on ext4.</param>
internal sealed class BlockCountingDisk(long blockSize, long directoryUsage) : IScanFileSystem
{
    private readonly SystemScanFileSystem disk = new();

    public bool IsWindows => disk.IsWindows;

    public char DirectorySeparator => disk.DirectorySeparator;

    public string GetFullPath(string path) => disk.GetFullPath(path);

    public ScanEntry? GetEntry(string fullPath) => disk.GetEntry(fullPath) is ScanEntry entry ? InBlocks(entry) : null;

    public ScanEntry? GetLinkTarget(string fullPath) => disk.GetLinkTarget(fullPath) is ScanEntry entry ? InBlocks(entry) : null;

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => [.. disk.ReadDirectory(fullPath).Select(InBlocks)];

    public IReadOnlyList<string> GetMountPoints() => disk.GetMountPoints();

    private ScanEntry InBlocks(ScanEntry entry) => entry with
    {
        DiskUsage = entry.Kind == ScanEntryKind.Directory ? directoryUsage : (entry.ApparentSize + blockSize - 1) / blockSize * blockSize,
    };
}
