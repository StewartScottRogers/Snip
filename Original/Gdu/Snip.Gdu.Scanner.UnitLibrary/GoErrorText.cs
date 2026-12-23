namespace Snip.Gdu.Scanner;

/// <summary>The error texts gdu prints, which carry Go's own wording of the operating system's error.</summary>
public static class GoErrorText
{
    /// <summary>The text for a root that does not exist, as Go's <c>os.Stat</c> words it.</summary>
    /// <param name="fullPath">The root's absolute path.</param>
    /// <param name="parent">What is at the root's parent path, or <see langword="null"/> when nothing is.</param>
    /// <param name="windows">Whether to word it as on Windows (measured) or on Linux and macOS.</param>
    /// <returns>The text after <c>Error: </c>.</returns>
    public static string MissingRoot(string fullPath, ScanEntry? parent, bool windows)
    {
        return StatFailure(fullPath, MissingEntry(parent, windows), windows);
    }

    /// <summary>The text of a failure of Go's <c>os.Stat</c>.</summary>
    /// <param name="path">The path it was given.</param>
    /// <param name="reason">The system's reason.</param>
    /// <param name="windows">Whether to word it as on Windows (measured) or on Linux and macOS.</param>
    /// <returns>The operation, the path and the reason.</returns>
    public static string StatFailure(string path, string reason, bool windows) =>
        $"{(windows ? "GetFileAttributesEx" : "stat")} {path}: {reason}";

    /// <summary>The text for a root that is a symbolic link leading nowhere, as Go's <c>os.Stat</c> words it.</summary>
    /// <param name="fullPath">The root's absolute path.</param>
    /// <param name="reason">Why the link cannot be followed.</param>
    /// <param name="windows">Whether to word it as on Windows or on Linux and macOS (both measured).</param>
    /// <returns>The text after <c>Error: </c>.</returns>
    public static string BrokenLinkRoot(string fullPath, string reason, bool windows) =>
        $"{(windows ? "CreateFile" : "stat")} {fullPath}: {reason}";

    /// <summary>The system's reason when nothing is at a path.</summary>
    /// <param name="parent">What is at its parent path, any link followed, or <see langword="null"/> when nothing is.</param>
    /// <param name="windows">Whether to word it as on Windows or on Linux and macOS (both measured).</param>
    /// <returns>The reason alone.</returns>
    public static string MissingEntry(ScanEntry? parent, bool windows)
    {
        bool parentIsDirectory = parent?.Kind == ScanEntryKind.Directory;
        if (windows)
        {
            return $"The system cannot find the {(parentIsDirectory ? "file" : "path")} specified.";
        }

        return parent is null || parentIsDirectory ? "no such file or directory" : "not a directory";
    }

    /// <summary>The system's reason when a symbolic link leads back to itself.</summary>
    /// <param name="windows">Whether to word it as on Windows or on Linux and macOS (both measured).</param>
    /// <returns>The reason alone.</returns>
    public static string LinkLoop(bool windows) =>
        windows ? "The name of the file cannot be resolved by the system." : "too many levels of symbolic links";

    /// <summary>The stderr line gdu prints when it cannot read an entry of a directory, and carries on.</summary>
    /// <param name="fullPath">The entry's absolute path.</param>
    /// <param name="reason">The system's reason, whose first letter gdu makes a capital.</param>
    /// <returns>The whole line, without its line ending.</returns>
    public static string CannotAccess(string fullPath, string reason) =>
        $"gdu: cannot access '{fullPath}': {char.ToUpperInvariant(reason[0])}{reason[1..]}";

    /// <summary>The text for two roots of which one is inside the other.</summary>
    /// <param name="inner">The root inside the other.</param>
    /// <param name="outer">The root holding it.</param>
    /// <returns>The text after <c>Error: </c>.</returns>
    public static string NestedRoot(string inner, string outer) =>
        $"directory {inner} is nested in {outer}, scanning both would count it twice";

    /// <summary>The stderr line gdu prints when it cannot read a directory, and carries on.</summary>
    /// <param name="fullPath">The directory's absolute path.</param>
    /// <param name="reason">Go's error text.</param>
    /// <returns>The whole line, without its line ending.</returns>
    public static string CannotReadDirectory(string fullPath, string reason) =>
        $"gdu: cannot read directory '{fullPath}': {reason}";

    /// <summary>Go's text for a failure to read a directory.</summary>
    /// <param name="failure">The failure .NET raised.</param>
    /// <param name="fullPath">The directory's absolute path.</param>
    /// <param name="isFile">Whether a file is at the path, not a directory.</param>
    /// <param name="windows">Whether to word it as on Windows (measured) or on Linux and macOS.</param>
    /// <returns>The reason gdu prints after the path.</returns>
    public static string DirectoryReadFailure(Exception failure, string fullPath, bool isFile, bool windows) =>
        (failure, isFile, windows) switch
        {
            (_, true, true) => "The system cannot find the path specified.",
            (_, true, false) => $"readdirent {fullPath}: not a directory",
            (UnauthorizedAccessException, _, true) => $"open {fullPath}: Access is denied.",
            (UnauthorizedAccessException, _, false) => $"open {fullPath}: permission denied",
            (_, _, true) => $"open {fullPath}: The system cannot find the file specified.",
            _ => $"open {fullPath}: no such file or directory",
        };
}
