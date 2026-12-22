namespace Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

/// <summary>
/// CPython 3.14.11's <c>glob.glob(pathname, recursive=True)</c> (<c>Lib/glob.py</c> lines 16-274) with
/// Windows paths: <c>*</c>, <c>?</c> and <c>[...]</c> match within a name, a <c>**</c> segment matches any
/// depth, and a name starting with <c>.</c> matches only a pattern that starts with one. Matches keep the
/// file system's order.
/// </summary>
/// <param name="fileSystem">The file system searched.</param>
internal sealed class NtGlob(IArgumentFileSystem fileSystem)
{
    private const string Recursive = "**";

    /// <summary>Returns the paths matching <paramref name="pathname"/>.</summary>
    /// <param name="pathname">The pattern.</param>
    /// <returns>The matches; none when it has no wildcard, where <c>glob</c> could only return <paramref name="pathname"/> itself.</returns>
    public IReadOnlyList<string> Match(string pathname)
    {
        if (!HasMagic(pathname))
        {
            return [];
        }

        // A leading ** also matches the current directory, as an empty path, which iglob drops.
        List<string> matches = [.. MatchPath(pathname, directoriesOnly: false)];
        if (matches is ["", ..])
        {
            matches.RemoveAt(0);
        }

        return matches;
    }

    private static bool HasMagic(string text) => text.AsSpan().ContainsAny('*', '?', '[');

    private static bool IsHidden(string name) => name.StartsWith('.');

    // _iglob, for a pathname that has a wildcard. When split returns the whole path as its head it is a drive
    // or UNC share, whose own wildcard characters (\\?\C:) are literal.
    private IEnumerable<string> MatchPath(string pathname, bool directoriesOnly)
    {
        (string head, string pattern) = NtPath.Split(pathname);
        IEnumerable<string> directories = head != pathname && HasMagic(head) ? MatchPath(head, directoriesOnly: true) : [head];
        return directories.SelectMany(directory =>
            MatchInDirectory(directory, pattern, directoriesOnly).Select(name => NtPath.Join(directory, name)));
    }

    private IEnumerable<string> MatchInDirectory(string directory, string pattern, bool directoriesOnly)
    {
        if (!HasMagic(pattern))
        {
            return MatchLiteral(directory, pattern);
        }

        return pattern == Recursive
            ? MatchRecursively(directory, directoriesOnly)
            : MatchNames(directory, pattern, directoriesOnly);
    }

    // _glob0: an empty name comes from a pattern ending in a separator, which matches only directories.
    private IEnumerable<string> MatchLiteral(string directory, string name)
    {
        bool matches = name.Length > 0 ? fileSystem.Exists(NtPath.Join(directory, name)) : fileSystem.IsDirectory(directory);
        return matches ? [name] : [];
    }

    // _glob1.
    private IEnumerable<string> MatchNames(string directory, string pattern, bool directoriesOnly)
    {
        FileNamePattern namePattern = new(pattern);
        return ListNames(directory, directoriesOnly)
            .Where(name => (IsHidden(pattern) || !IsHidden(name)) && namePattern.IsMatch(name));
    }

    // _glob2: the directory itself, as an empty name, then everything below it.
    private IEnumerable<string> MatchRecursively(string directory, bool directoriesOnly)
    {
        IEnumerable<string> below = ListBelow(directory, directoriesOnly);
        return directory.Length == 0 || fileSystem.IsDirectory(directory) ? below.Prepend(string.Empty) : below;
    }

    // _rlistdir.
    private IEnumerable<string> ListBelow(string directory, bool directoriesOnly)
    {
        foreach (string name in ListNames(directory, directoriesOnly).Where(name => !IsHidden(name)))
        {
            yield return name;
            foreach (string below in ListBelow(NtPath.Join(directory, name), directoriesOnly))
            {
                yield return NtPath.Join(name, below);
            }
        }
    }

    // _iterdir.
    private IEnumerable<string> ListNames(string directory, bool directoriesOnly)
    {
        IReadOnlyList<string> names = fileSystem.ListNames(directory.Length == 0 ? "." : directory);
        return directoriesOnly ? names.Where(name => fileSystem.IsDirectory(NtPath.Join(directory, name))) : names;
    }
}
