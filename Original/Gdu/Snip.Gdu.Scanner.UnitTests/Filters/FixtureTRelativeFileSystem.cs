namespace Snip.Gdu.Scanner.Filters;

/// <summary>The real disk with its current directory set to a fixture's directory, so a relative pattern's twin is spelled as gdu run there spells it.</summary>
internal sealed class FixtureTRelativeFileSystem(string currentDirectory) : IScanFileSystem
{
    private readonly SystemScanFileSystem _disk = new(windows: OperatingSystem.IsWindows());

    public bool IsWindows => _disk.IsWindows;

    public char DirectorySeparator => _disk.DirectorySeparator;

    public string GetFullPath(string path) => _disk.GetFullPath(Path.Combine(currentDirectory, path));

    public ScanEntry? GetEntry(string fullPath) => _disk.GetEntry(fullPath);

    public ScanEntry? GetLinkTarget(string fullPath) => _disk.GetLinkTarget(fullPath);

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => _disk.ReadDirectory(fullPath);

    public IReadOnlyList<string> GetMountPoints() => _disk.GetMountPoints();
}
