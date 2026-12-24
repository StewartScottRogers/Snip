namespace Snip.Gdu;

/// <summary>Takes a path apart as Go's <c>path/filepath</c> does, from its text alone.</summary>
internal static class GoFilePath
{
    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    /// <summary>Go's <c>filepath.Dir</c>: the clean path of the directory that holds a path, <c>.</c> for a name alone.</summary>
    /// <param name="path">The path as given.</param>
    public static string DirectoryOf(string path)
    {
        string root = RootOf(path);
        string rest = path[root.Length..];
        return Clean(root, rest[..(rest.LastIndexOfAny(Separators) + 1)]);
    }

    /// <summary>Go's <c>filepath.Base</c> of a path that names something: its last name, whatever separators end it.</summary>
    /// <param name="path">The path as given.</param>
    public static string NameOf(string path) =>
        path[RootOf(path).Length..].Split(Separators, StringSplitOptions.RemoveEmptyEntries).LastOrDefault(".");

    /// <summary>Go's <c>os.CreateTemp</c> puts a name after a directory so: with one separator between them, and nothing cleaned.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="name">The name.</param>
    public static string Join(string directory, string name) =>
        Path.EndsInDirectorySeparator(directory) ? directory + name : directory + Path.DirectorySeparatorChar + name;

    // .NET gives none for a name of only spaces on Windows.
    private static string RootOf(string path) => Path.GetPathRoot(path) ?? string.Empty;

    private static string Clean(string root, string rest)
    {
        bool isFromARoot = Path.EndsInDirectorySeparator(root);
        IEnumerable<string> names = WithoutDots(rest.Split(Separators, StringSplitOptions.RemoveEmptyEntries), isFromARoot);
        string cleaned = root.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar) + string.Join(Path.DirectorySeparatorChar, names);
        return cleaned.Length == root.Length && !isFromARoot ? cleaned + "." : cleaned;
    }

    // A root is above itself; above the working directory the dots stay.
    private static List<string> WithoutDots(string[] names, bool isFromARoot)
    {
        List<string> kept = [];
        foreach (string name in names.Where(name => name != "."))
        {
            if (name != "..")
            {
                kept.Add(name);
            }
            else if (kept.LastOrDefault("..") != "..")
            {
                kept.RemoveAt(kept.Count - 1);
            }
            else if (!isFromARoot)
            {
                kept.Add(name);
            }
        }

        return kept;
    }
}
