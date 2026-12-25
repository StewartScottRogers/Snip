namespace Snip.Fd.Output;

/// <summary>
/// The path text operations fd applies to a result before printing it, with the semantics of
/// Rust's <c>std::path</c> that fd relies on: '/' is always a separator, and the native
/// separator (the '\' on Windows) is one too.
/// </summary>
public static class FdPathText
{
    /// <summary>
    /// Removes a leading current directory component, as fd does by default when no search path
    /// is given: <c>./src/main.rs</c> becomes <c>src/main.rs</c>, and <c>.</c> becomes empty.
    /// A path that would then start with <c>-</c> is left whole, as fd leaves it: a program given <c>./-f</c>
    /// cannot take it for an option.
    /// </summary>
    /// <param name="path">The path as the walk produced it.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns>The path without its leading <c>.</c> component, or the path itself.</returns>
    public static string StripCurrentDirectory(string path, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        string stripped = WithoutCurrentDirectory(path, nativeSeparator);
        return stripped.StartsWith('-') ? path : stripped;
    }

    /// <summary>The last component of the path (fd's <c>{/}</c>), or the path itself when it has none.</summary>
    /// <param name="path">The path.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns>The file name.</returns>
    public static string Basename(string path, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        return FileName(path, nativeSeparator) ?? path;
    }

    /// <summary>
    /// The parent directory (fd's <c>{//}</c>): <c>.</c> for a bare name, the drive for a name in its current folder
    /// (<c>C:</c> of <c>C:x</c>), and the root itself (<c>/</c>, <c>C:\</c>) when the parent is a root.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns>The parent directory.</returns>
    public static string Parent(string path, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        int last = LastSeparator(path, nativeSeparator);
        int prefix = FdPathComponents.PrefixLength(path, nativeSeparator);
        if (last < prefix)
        {
            return prefix == 0 ? "." : path[..prefix];
        }

        int end = last;
        while (end > 0 && IsSeparator(path[end - 1], nativeSeparator))
        {
            end--;
        }

        return IsRoot(path[..end], nativeSeparator) ? path[..(end + 1)] : path[..end];
    }

    /// <summary>
    /// The path without the extension of its last component (fd's <c>{.}</c>), with a leading
    /// current directory component removed: <c>./src/main.rs</c> becomes <c>src/main</c>, and
    /// <c>./-f.txt</c> becomes <c>-f</c>, since fd keeps the <c>./</c> before a dash only in a whole path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns>The path without its extension.</returns>
    public static string RemoveExtension(string path, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        string? name = FileName(path, nativeSeparator);
        if (name is null)
        {
            return WithoutCurrentDirectory(path, nativeSeparator);
        }

        string directory = Parent(path, nativeSeparator);
        string joined = IsSeparator(directory[^1], nativeSeparator) || IsRoot(directory, nativeSeparator)
            ? directory + FileStem(name)
            : directory + nativeSeparator + FileStem(name);
        return WithoutCurrentDirectory(joined, nativeSeparator);
    }

    /// <summary>The last component without its extension (fd's <c>{/.}</c>).</summary>
    /// <param name="path">The path.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns>The file name without its extension.</returns>
    public static string BasenameWithoutExtension(string path, char nativeSeparator) =>
        RemoveExtension(Basename(path, nativeSeparator), nativeSeparator);

    /// <summary>
    /// Replaces every native separator with the <c>--path-separator</c> text; '/' is left as it is,
    /// as fd leaves it on Windows.
    /// </summary>
    /// <param name="text">The path text.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <param name="pathSeparator">The separator to print, or <see langword="null"/> to keep the native one.</param>
    /// <returns>The text with its separators replaced.</returns>
    public static string ReplaceSeparator(string text, char nativeSeparator, string? pathSeparator)
    {
        ArgumentNullException.ThrowIfNull(text);
        return pathSeparator is null ? text : text.Replace(nativeSeparator.ToString(), pathSeparator, StringComparison.Ordinal);
    }

    /// <summary>Whether the character separates path components: '/' or the native separator.</summary>
    /// <param name="character">The character.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns><see langword="true"/> for a separator.</returns>
    public static bool IsSeparator(char character, char nativeSeparator) =>
        character == '/' || character == nativeSeparator;

    /// <summary>Where the last component starts: after the last separator, or after the drive of a path such as <c>C:x</c>.</summary>
    /// <param name="path">The path.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns>The index of the component's first character; the path's length when it has none.</returns>
    public static int NameStart(string path, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Math.Max(LastSeparator(path, nativeSeparator) + 1, FdPathComponents.PrefixLength(path, nativeSeparator));
    }

    private static string WithoutCurrentDirectory(string path, char nativeSeparator)
    {
        if (path == ".")
        {
            return string.Empty;
        }

        return StartsWithCurrentDirectory(path, nativeSeparator)
            ? path[SkipSeparators(path, 1, nativeSeparator)..]
            : path;
    }

    private static bool StartsWithCurrentDirectory(string path, char nativeSeparator) =>
        path.Length > 1 && path[0] == '.' && IsSeparator(path[1], nativeSeparator);

    private static int SkipSeparators(string path, int start, char nativeSeparator)
    {
        int index = start;
        while (index < path.Length && IsSeparator(path[index], nativeSeparator))
        {
            index++;
        }

        return index;
    }

    private static string? FileName(string path, char nativeSeparator)
    {
        string name = path[NameStart(path, nativeSeparator)..];
        return name is "" or "." or ".." ? null : name;
    }

    private static string FileStem(string name)
    {
        int dot = name.LastIndexOf('.');
        return dot <= 0 ? name : name[..dot];
    }

    private static int LastSeparator(string path, char nativeSeparator) =>
        path.LastIndexOfAny(['/', nativeSeparator]);

    private static bool IsRoot(string prefix, char nativeSeparator) =>
        prefix.Length == FdPathComponents.PrefixLength(prefix, nativeSeparator);
}
