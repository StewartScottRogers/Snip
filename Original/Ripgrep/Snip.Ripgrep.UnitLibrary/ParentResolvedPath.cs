namespace Snip.Ripgrep;

/// <summary>
/// The path the system reaches for one with <c>..</c> in it. Off Windows the system takes <c>..</c> from where a link before it leads,
/// but .NET drops it from the text before it opens the path, so what comes up to the last <c>..</c> is resolved first (ADR-0494).
/// </summary>
internal static class ParentResolvedPath
{
    private const char UnixSeparator = '/';
    private const string ParentDirectory = "..";

    /// <summary>Gives the path to hand to .NET.</summary>
    /// <param name="path">A full path, its <c>..</c> still in it.</param>
    /// <param name="isWindows">Whether the paths are those of Windows, which drops <c>..</c> from the text itself.</param>
    /// <param name="findRealPath">Gives the path without links that a path leads to, or <see langword="null"/> when there is none.</param>
    /// <returns>
    /// The path itself when it has no <c>..</c> to resolve; otherwise the real path of what comes up to the last one, with the rest after it.
    /// <see langword="null"/> when the system reaches nothing there, as through a folder that does not exist or a file.
    /// </returns>
    public static string? Of(string path, bool isWindows, Func<string, string?> findRealPath)
    {
        string[] parts = path.Split(UnixSeparator);
        int last = isWindows ? -1 : Array.LastIndexOf(parts, ParentDirectory);
        if (last < 0)
        {
            return path;
        }

        string? real = findRealPath(string.Join(UnixSeparator, parts[..(last + 1)]));
        return real is null ? null : string.Join(UnixSeparator, parts[(last + 1)..].Prepend(real));
    }
}
