namespace Snip.Gdu.Report.Json;

/// <summary>The names and paths of an imported tree, as gdu's import checks and joins them.</summary>
internal static class ImportedNames
{
    private static readonly HashSet<string> NotNames = new(StringComparer.Ordinal) { string.Empty, ".", ".." };

    private static readonly char[] Forbidden = ['/', '\0'];

    private static readonly char[] ForbiddenOnWindows = ['/', '\0', '\\'];

    /// <summary>Tells whether a name is one path element: not empty, <c>.</c> or <c>..</c>, and without a slash, a NUL or, on Windows, a backslash.</summary>
    public static bool IsPathElement(string name, bool windows) =>
        !NotNames.Contains(name) && name.IndexOfAny(windows ? ForbiddenOnWindows : Forbidden) < 0;

    /// <summary>The path of the top directory: its name as written, with slashes turned to backslashes on Windows.</summary>
    public static string TopPath(string name, bool windows) => windows ? name.Replace('/', '\\') : name;

    /// <summary>Joins a directory's path and an entry's name with the platform's separator.</summary>
    public static string Join(string path, string name, bool windows)
    {
        char separator = windows ? '\\' : '/';
        return path.Length == 0 || path[^1] == separator ? path + name : path + separator + name;
    }
}
