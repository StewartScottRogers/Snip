namespace Snip.Bat.Wildcards;

/// <summary>A tree in memory with the paths of Windows. Names count as they are written, and a path starts at the working directory unless it names a drive or a share.</summary>
/// <param name="files">The files, with backslashes. Their directories exist too.</param>
internal sealed class FakeWildcardFiles(params string[] files) : IWildcardFiles
{
    /// <summary>The directories that cannot be listed.</summary>
    public HashSet<string> Locked { get; } = [];

    public bool Exists(string path) => IsDirectory(path) || files.Contains(Normalize(path));

    public bool IsDirectory(string path) => Normalize(path) is { Length: 0 } || files.Any(file => file.StartsWith(Normalize(path) + '\\', StringComparison.Ordinal));

    public IReadOnlyList<WildcardEntry>? List(string directory)
    {
        string start = Normalize(directory) is { Length: > 0 } path ? path + '\\' : string.Empty;
        return Locked.Contains(Normalize(directory)) ? null
            : [.. files.Where(file => file.StartsWith(start, StringComparison.Ordinal)).Select(file => file[start.Length..].Split('\\'))
                .Select(rest => new WildcardEntry(rest[0], rest.Length > 1)).Distinct()];
    }

    // The working directory of every drive is its root.
    private static string WithDriveApart(string path) => WildcardRoot.IsDrive(path, 0) ? path[..2] + '\\' + path[2..] : path;

    private static string Normalize(string path)
    {
        List<string> names = [];
        foreach (string name in WithDriveApart(path).Split('/', '\\').Where(name => name is not ("" or ".")))
        {
            if (name != "..")
            {
                names.Add(name);
            }
            else if (names.Count > 0)
            {
                names.RemoveAt(names.Count - 1);
            }
        }

        return string.Join('\\', names);
    }
}
