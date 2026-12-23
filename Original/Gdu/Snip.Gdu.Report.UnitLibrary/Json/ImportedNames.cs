namespace Snip.Gdu.Report.Json;

/// <summary>The names of an imported tree, as gdu's import checks them, and the separator it joins them with.</summary>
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

    /// <summary>The platform's separator between the names of a path.</summary>
    public static char Separator(bool windows) => windows ? '\\' : '/';
}
