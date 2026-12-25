namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// Where a file really is when its path, or the text of a link it leads through, holds <c>..</c>, for code that hands .NET a path
/// (ADR-0305). Linux and macOS follow <c>..</c> from the directory in front of it, which must exist; .NET takes <c>x/..</c> out
/// of the text first, and would name another file where <c>x</c> is a link or missing.
/// </summary>
/// <param name="readLinkText">Gives a symbolic link's own text, or <see langword="null"/> for a path that is not a link.</param>
/// <param name="directoryExists">Whether a path is a directory that exists.</param>
public sealed class SystemPathFollowing(Func<string, string?> readLinkText, Func<string, bool> directoryExists)
{
    /// <summary>How many links Linux follows in one path before it calls it a loop.</summary>
    private const int MaximumLinks = 40;

    /// <summary>Gets the paths of the real disk.</summary>
    public static SystemPathFollowing OnDisk { get; } = new(ReadLinkText, Directory.Exists);

    /// <summary>
    /// The path without <c>..</c> that names the same file, or, when a directory in front of a <c>..</c> does not exist, a
    /// path inside that directory, which fails to open as the path given does.
    /// </summary>
    /// <param name="path">The file's path.</param>
    /// <param name="currentDirectory">The full path a relative <paramref name="path"/> starts from.</param>
    /// <param name="isWindows">Whether the platform is Windows, whose own <c>open</c> takes <c>x/..</c> out of the text as .NET does.</param>
    /// <returns>The path to give .NET.</returns>
    public string WithoutParentReferences(string path, string currentDirectory, bool isWindows)
    {
        int lastParent = $"/{path}".LastIndexOf("/../", StringComparison.Ordinal);
        if (isWindows || lastParent < 0)
        {
            return path;
        }

        string rest = path[(lastParent + 2)..];
        return Follow(path[..(lastParent + 2)], StartOf(path, currentDirectory.TrimEnd('/'))) + rest;
    }

    /// <summary>
    /// The path of the file that a path leads to, off Windows, once a link in its last name is followed, and the links that link leads to.
    /// </summary>
    /// <param name="fullPath">The file's path, from the root and without <c>..</c>.</param>
    /// <returns>The path of what is no link; it need not exist.</returns>
    /// <exception cref="IOException">The links lead round in a loop.</exception>
    public string WithoutFinalLinks(string fullPath)
    {
        ArgumentNullException.ThrowIfNull(fullPath);
        string path = fullPath;
        for (int links = 0; links < MaximumLinks; links++)
        {
            if (readLinkText(path) is not string linkText)
            {
                return path;
            }

            string directory = path[..(path.LastIndexOf('/') + 1)];
            path = WithoutParentReferences(StartOf(linkText, directory) + linkText, string.Empty, isWindows: false);
        }

        throw new IOException($"Too many levels of symbolic links: {fullPath}");
    }

    /// <summary>A symbolic link's own text, or <see langword="null"/> for a path that is not a link.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The text.</returns>
    internal static string? ReadLinkText(string path) => new FileInfo(path).LinkTarget;

    /// <summary>The directory a path's names lead to from <paramref name="directory"/>, or the first one before a <c>..</c> that does not exist.</summary>
    private string Follow(string path, string directory)
    {
        Stack<string> names = new();
        PushNames(names, path);
        int links = 0;
        while (names.TryPop(out string? name))
        {
            if (name == "..")
            {
                if (!directoryExists(directory + "/"))
                {
                    return directory;
                }

                directory = directory[..Math.Max(directory.LastIndexOf('/'), 0)];
                continue;
            }

            string next = $"{directory}/{name}";
            string? linkText = links < MaximumLinks ? readLinkText(next) : null;
            if (linkText is null)
            {
                directory = next;
                continue;
            }

            links++;
            directory = StartOf(linkText, directory);
            PushNames(names, linkText);
        }

        return directory;
    }

    /// <summary>The directory a path's first name is in; the root is the empty text.</summary>
    private static string StartOf(string path, string currentDirectory) => path.StartsWith('/') ? string.Empty : currentDirectory;

    private static void PushNames(Stack<string> names, string path)
    {
        foreach (string name in path.Split('/').Where(name => name is not ("" or ".")).Reverse())
        {
            names.Push(name);
        }
    }
}
