using Snip.Ignore;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>Names ignore files as rg 16.0.0 does in its messages.</summary>
/// <param name="options">Which ignore files apply.</param>
/// <param name="isWindows">Whether paths are Windows'.</param>
internal sealed class IgnoreFileNames(IgnoreOptions options, bool isWindows)
{
    private static readonly string[] DevicePrefixes = [@"\\?\", @"\\.\"];

    private static readonly string ExcludeFile = Path.Join("info", "exclude");

    // The files read from each directory without being named on the command line.
    private readonly string[] ownFiles =
    [
        .. options.CustomFileNames,
        .. When(options.UseDotIgnore, ".ignore"),
        .. When(options.UseGitIgnore, ".gitignore"),
        .. When(options.UseGitExclude, Path.Join(".git", "info", "exclude")),
    ];

    /// <summary>Whether a file read while a directory was opened is an ignore file, rather than one of git's that leads to one.</summary>
    /// <param name="path">The file's full path.</param>
    public bool IsIgnoreFile(string path) => IsExcludeFile(path) || DirectoryOf(path) is not null;

    /// <summary>The directory whose own ignore file this is; null when it is no directory's, or is the exclude file of a linked worktree.</summary>
    /// <param name="path">The file's full path.</param>
    public string? DirectoryOf(string path)
    {
        string? ownFile = Array.Find(ownFiles, name => path.EndsWith(Path.DirectorySeparatorChar + name, StringComparison.Ordinal));
        return ownFile is null ? null : Path.TrimEndingDirectorySeparator(path[..^ownFile.Length]);
    }

    /// <summary>The file as rg names it when it applies in a walk.</summary>
    /// <param name="path">The file: a full path, or for an <c>--ignore-file</c> the path as given.</param>
    /// <param name="root">Where the walk started.</param>
    public string Name(string path, WalkedRoot root)
    {
        if (DirectoryOf(path) is string directory)
        {
            if (IsWithin(directory, root.FullPath))
            {
                return ShownPath.Join(root.ShownPath, WithGitsSlash(Path.GetRelativePath(root.FullPath, path)));
            }

            if (IsWithin(root.FullPath, directory))
            {
                return Canonical(path);
            }
        }

        return WithGitsSlash(path);
    }

    /// <summary>
    /// The path in the one form Rust's <c>canonicalize</c> has for it on Windows, with the long-path prefix and a capital drive letter;
    /// elsewhere the path itself. The letter case of the names, and links among them, stay as they are.
    /// </summary>
    /// <param name="path">A full path, which may have such a prefix already.</param>
    public string Canonical(string path)
    {
        if (!isWindows)
        {
            return path;
        }

        string bare = path;
        if (DevicePrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal)))
        {
            bare = path[4..];
        }
        else if (path.StartsWith(@"\\", StringComparison.Ordinal))
        {
            bare = @"UNC\" + path[2..];
        }

        return @"\\?\" + char.ToUpperInvariant(bare[0]) + bare[1..];
    }

    private static bool IsWithin(string path, string directory) =>
        path == directory || path.StartsWith(Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    // rg joins "info/exclude" to the repository's path as one name, so its slash stays on Windows.
    private static string WithGitsSlash(string path) =>
        IsExcludeFile(path) ? path[..^ExcludeFile.Length] + "info/exclude" : path;

    private static bool IsExcludeFile(string path) => path.EndsWith(Path.DirectorySeparatorChar + ExcludeFile, StringComparison.Ordinal);

    private static string[] When(bool isRead, string name) => isRead ? [name] : [];
}
