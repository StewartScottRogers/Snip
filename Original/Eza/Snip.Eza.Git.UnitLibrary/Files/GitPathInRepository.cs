namespace Snip.Eza.Git.Files;

/// <summary>
/// Resolves a path a repository's own files hold (<c>gitdir:</c>, <c>commondir</c>, <c>alternates</c>, an include,
/// <c>core.worktree</c>). A listing must not be made to reach another computer, so a path that leaves this one for a
/// network share is refused, unless the repository is on a share itself (ADR-0326).
/// </summary>
internal static class GitPathInRepository
{
    /// <summary>Returns the full path, or <see langword="null"/> when the text holds none that may be followed.</summary>
    /// <param name="baseDirectory">The full path a relative one starts at.</param>
    /// <param name="path">The path as the file holds it.</param>
    /// <returns>The full path, or <see langword="null"/>.</returns>
    public static string? Resolve(string baseDirectory, string path)
    {
        if (path.Length == 0 || path.Contains('\0', StringComparison.Ordinal))
        {
            return null;
        }

        string full = Path.GetFullPath(path, baseDirectory);
        return IsOnNetwork(full) && !IsOnNetwork(baseDirectory) ? null : full;
    }

    // Two separators start a share or a device on Windows; elsewhere GetFullPath leaves one.
    private static bool IsOnNetwork(string fullPath) => fullPath.StartsWith(@"\\", StringComparison.Ordinal);
}
