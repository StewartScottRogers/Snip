using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

/// <summary>A disk holding one directory <c>/d</c> inside another, <paramref name="levels"/> in all, for a tree too deep to list entry by entry.</summary>
/// <param name="levels">How many directories there are.</param>
internal sealed class NestedDirectories(int levels) : IScanFileSystem
{
    public bool IsWindows => false;

    public char DirectorySeparator => '/';

    public string GetFullPath(string path) => path;

    public ScanEntry? GetEntry(string fullPath) => new("d", fullPath, ScanEntryKind.Directory, 0, 0, DateTimeOffset.UnixEpoch);

    public ScanEntry? GetLinkTarget(string fullPath) => null;

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => fullPath.Length < levels * "/d".Length ? [GetEntry(fullPath + "/d")!] : [];

    public IReadOnlyList<string> GetMountPoints() => [];
}
