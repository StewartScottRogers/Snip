namespace Snip.Gdu.Scanner;

/// <summary>A disk where each directory read holds one more, <paramref name="levels"/> in all. Every one has the same path, since paths as long as the tree is deep would take most of a test's time.</summary>
/// <param name="levels">How many directories there are, read once each.</param>
internal sealed class NestedDirectories(int levels) : IScanFileSystem
{
    private int _read;

    public bool IsWindows => false;

    public char DirectorySeparator => '/';

    public string GetFullPath(string path) => path;

    public ScanEntry? GetEntry(string fullPath) => new("d", "/d", ScanEntryKind.Directory, 0, 0, DateTimeOffset.UnixEpoch);

    public ScanEntry? GetLinkTarget(string fullPath) => null;

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => Interlocked.Increment(ref _read) < levels ? [GetEntry(fullPath)!] : [];

    public IReadOnlyList<string> GetMountPoints() => [];
}
