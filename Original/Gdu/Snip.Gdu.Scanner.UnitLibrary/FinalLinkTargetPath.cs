namespace Snip.Gdu.Scanner;

/// <summary>Finds the path a symbolic link finally leads to, name by name as Go's <c>filepath.EvalSymlinks</c> does.</summary>
/// <remarks>
/// .NET's <c>ResolveLinkTarget</c> is not used: off Windows it takes <c>..</c> out of the text before it follows the
/// directories in front, so a relative link seen through a linked directory leads elsewhere, and it throws on a loop.
/// </remarks>
internal static class FinalLinkTargetPath
{
    /// <summary>How many links one path may lead through before it counts as a loop, as in Go.</summary>
    public const int MaximumLinks = 255;

    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    /// <summary>Follows every link in a path.</summary>
    /// <param name="fullPath">The absolute path.</param>
    /// <param name="readLinkText">Gives a link's own text, or <see langword="null"/> for a path that is not a link.</param>
    /// <returns>The path with no link in it, whether or not anything is there, or <see langword="null"/> for a loop.</returns>
    public static string? Resolve(string fullPath, Func<string, string?> readLinkText)
    {
        string resolved = Path.GetPathRoot(fullPath)!;
        Stack<string> names = new();
        PushNames(names, fullPath);
        int links = 0;
        while (names.TryPop(out string? name))
        {
            string next = Enter(resolved, name);
            string? text = name == ".." ? null : readLinkText(next);
            if (text is null)
            {
                resolved = next;
                continue;
            }

            if (++links > MaximumLinks)
            {
                return null;
            }

            resolved = Path.IsPathRooted(text) ? Path.GetPathRoot(Path.GetFullPath(text, resolved))! : resolved;
            PushNames(names, text);
        }

        return resolved;
    }

    // What is resolved holds no link, so the directory above it is the one its path names; a root is above itself.
    private static string Enter(string resolved, string name) =>
        name == ".." ? Path.GetDirectoryName(resolved) ?? resolved : Path.Join(resolved, name);

    private static void PushNames(Stack<string> names, string path)
    {
        string[] split = path[Path.GetPathRoot(path)!.Length..].Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        foreach (string name in split.Where(name => name != ".").Reverse())
        {
            names.Push(name);
        }
    }
}
