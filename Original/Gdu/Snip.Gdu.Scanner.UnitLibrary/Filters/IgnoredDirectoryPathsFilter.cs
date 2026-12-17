namespace Snip.Gdu.Scanner.Filters;

/// <summary>gdu's <c>--ignore-dirs</c> (<c>-i</c>): leaves out the directories at the given paths, each also matched in its absolute or relative spelling.</summary>
public sealed class IgnoredDirectoryPathsFilter : IScanFilter
{
    private readonly HashSet<string> _paths = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="IgnoredDirectoryPathsFilter"/> class.</summary>
    /// <param name="paths">The paths to leave out, as given.</param>
    /// <param name="fileSystem">The file system whose current directory and platform spell each path's twin.</param>
    public IgnoredDirectoryPathsFilter(IEnumerable<string> paths, IScanFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(fileSystem);
        foreach (string path in paths)
        {
            _paths.Add(path);
            if (GoPathTwin.Of(path, fileSystem) is string twin)
            {
                _paths.Add(twin);
            }
        }
    }

    /// <summary>Gets the paths gdu leaves out when <c>--ignore-dirs</c> is not given.</summary>
    public static IReadOnlyList<string> DefaultPaths { get; } = ["/proc", "/dev", "/sys", "/run"];

    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        return !_paths.Contains(directory.FullPath);
    }

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file) => true;
}
