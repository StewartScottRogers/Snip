namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Finds the absolute path a hyperlink points at, as rg 16.0.0 does for <c>{path}</c>.</summary>
public static class HyperlinkTarget
{
    /// <summary>
    /// The absolute form of a printed path. On Windows it is made absolute against the working directory without touching the
    /// file system (rg's <c>std::path::absolute</c>). Elsewhere it is canonicalized (rg's <c>canonicalize</c>): the path must exist,
    /// and each symbolic link along it is followed.
    /// </summary>
    /// <param name="path">The path as printed.</param>
    /// <param name="isWindows">Whether the process runs on Windows.</param>
    /// <returns>The absolute path, or <see langword="null"/> when a path that is canonicalized does not exist.</returns>
    public static string? Resolve(string path, bool isWindows)
    {
        ArgumentNullException.ThrowIfNull(path);
        string full = Path.GetFullPath(path);
        return isWindows ? full : Canonical(full);
    }

    private static string? Canonical(string full)
    {
        if (!Path.Exists(full))
        {
            return null;
        }

        string resolved = Path.GetPathRoot(full)!;
        foreach (string component in full[resolved.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            string next = Path.Join(resolved, component);
            string? target = new FileInfo(next).ResolveLinkTarget(returnFinalTarget: true)?.FullName;

            // A link's target may itself sit under a link (macOS's /var is /private/var), so it is canonicalized in turn.
            resolved = target is null ? next : Canonical(target)!;
        }

        return resolved;
    }
}
