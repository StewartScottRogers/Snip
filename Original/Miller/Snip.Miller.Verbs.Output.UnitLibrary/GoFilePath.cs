namespace Snip.Miller.Verbs.Output;

/// <summary>Go's <c>filepath.Join</c>, which <c>split --folder</c> and wildcards on Windows make their paths with, and mlr's error texts show.</summary>
public static class GoFilePath
{
    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    /// <summary>
    /// Joins a name to a folder and cleans the result by its text alone: one separator between parts, no <c>.</c>, and
    /// <c>..</c> together with the part before it removed.
    /// </summary>
    /// <param name="folder">The folder, not empty.</param>
    /// <param name="name">The name, which may hold separators.</param>
    /// <returns>The path.</returns>
    public static string Join(string folder, string name)
    {
        string path = folder + Path.DirectorySeparatorChar + name;
        string root = Path.GetPathRoot(path)!; // Never null: the path holds a separator.
        bool isAbsolute = Path.IsPathFullyQualified(path) || root.EndsWith(Path.DirectorySeparatorChar);
        string rest = string.Join(Path.DirectorySeparatorChar, CleanParts(path[root.Length..], isAbsolute));
        string start = isAbsolute && !root.EndsWith(Path.DirectorySeparatorChar) ? root + Path.DirectorySeparatorChar : root;
        return KeepRelative(start, rest);
    }

    private static List<string> CleanParts(string path, bool isAbsolute)
    {
        List<string> parts = [];
        foreach (string part in path.Split(Separators).Where(IsNotEmptyOrDot))
        {
            if (part != "..")
            {
                parts.Add(part);
            }
            else if (EndsInName(parts))
            {
                parts.RemoveAt(parts.Count - 1);
            }
            else if (!isAbsolute)
            {
                parts.Add(part);
            }
        }

        return parts;
    }

    private static bool IsNotEmptyOrDot(string part) => part.Length > 0 && part != ".";

    private static bool EndsInName(List<string> parts) => parts.Count > 0 && parts[^1] != "..";

    // As Go does, a path with no root stays so when cleaning leaves a drive (x/../c:/y) in front.
    private static string KeepRelative(string start, string rest)
    {
        if (start.Length > 0)
        {
            return start + rest;
        }

        return rest.Length == 0 ? "." : Path.GetPathRoot(rest.AsSpan()).Length == 0 ? rest : "." + Path.DirectorySeparatorChar + rest;
    }
}
