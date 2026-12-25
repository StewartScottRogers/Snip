using System.Text.RegularExpressions;
using Snip.Eza.Metadata;
using Snip.UnixPaths;

namespace Snip.Eza.Listing;

/// <summary>How eza 0.23.5 prints a FILE argument's path, measured from the pinned binary.</summary>
/// <remarks>
/// A file argument is printed as its parent and its file name joined with the platform's separator, trailing separators
/// and a trailing <c>.</c> dropped from both: <c>src/main.rs</c> is <c>src\main.rs</c> on Windows, <c>./src/.</c> is <c>.\src</c>,
/// <c>src/../a.txt</c> is <c>src/..\a.txt</c>, <c>src/</c> is <c>src</c>. A path with no parent is printed as it is, but for
/// a Windows drive or share: its root is printed <c>\</c>, and an entry of its root <c>C:\\Windows</c>.
/// </remarks>
internal static partial class EzaPathText
{
    private static readonly char[] UnixSeparators = ['/'];
    private static readonly char[] WindowsSeparators = ['\\', '/'];

    /// <summary>Splits an argument into the parent eza prints before its file name, and the file name.</summary>
    /// <param name="path">The argument as given.</param>
    /// <param name="windows">Whether <c>\</c> also separates and joins with <c>\</c>, and a drive or share may stand before the path.</param>
    /// <returns>The parent with its separator (empty when there is none) and the file name.</returns>
    public static (string Parent, string FileName) Split(string path, bool windows) =>
        windows ? SplitOnWindows(path) : SplitAfter(string.Empty, TrimEnd(path, UnixSeparators), UnixSeparators);

    /// <summary>Quotes a path as Rust's <c>Debug</c> does in eza's error messages: <c>"nosuch"</c>, <c>"a.txt\r"</c>.</summary>
    /// <param name="path">The path.</param>
    /// <param name="windows">Whether it is a Windows path, which holds no bytes.</param>
    /// <returns>The quoted path.</returns>
    public static string Quote(string path, bool windows) => windows ? RustDebugText.Quote(path) : RustDebugText.QuoteUnixPath(path);

    /// <summary>Gives a path or name as eza prints it, with U+FFFD for what is not UTF-8.</summary>
    /// <param name="path">The path, as <see cref="PathBytes"/> reads it off Windows.</param>
    /// <param name="windows">Whether it is a Windows path, which holds no bytes.</param>
    /// <returns>The text.</returns>
    public static string Shown(string path, bool windows) => windows ? path : PathBytes.ReplacementTextOf(path);

    private static (string Parent, string FileName) SplitOnWindows(string path)
    {
        Match volume = Volume().Match(path);
        string rest = TrimEnd(path[volume.Length..], WindowsSeparators);
        if (volume.Success && (rest.Length == 0 || rest == "."))
        {
            return (string.Empty, volume.Groups["share"].Success ? WindowsSeparators[0].ToString() : volume.Value + rest);
        }

        return SplitAfter(volume.Value, rest, WindowsSeparators);
    }

    // Splits what follows a drive or share (or nothing). The first separator is the one that joins.
    private static (string Parent, string FileName) SplitAfter(string volume, string path, char[] separators)
    {
        string joiner = separators[0].ToString();
        int last = path.LastIndexOfAny(separators);
        string fileName = path[(last + 1)..];
        if (fileName.Length == 0)
        {
            return (string.Empty, joiner);
        }

        return (last < 0 ? JoinToVolume(volume, joiner) : Parent(volume, TrimEnd(path[..(last + 1)], separators), separators, joiner), fileName);
    }

    // Measured: C:Windows is printed C:\Windows.
    private static string JoinToVolume(string volume, string joiner) => volume.Length == 0 ? string.Empty : volume + joiner;

    // Measured: the root alone is not followed by a second separator (/Windows is \Windows), a drive's or a share's is (C:/Windows is C:/\Windows).
    private static string Parent(string volume, string directory, char[] separators, string joiner)
    {
        bool isRootAlone = volume.Length == 0 && directory.Length == 1 && separators.Contains(directory[0]);
        return isRootAlone ? joiner : volume + directory + joiner;
    }

    private static string TrimEnd(string path, char[] separators)
    {
        string trimmed = path;
        while (trimmed.Length > 1 && (separators.Contains(trimmed[^1]) || EndsWithCurrentDirectory(trimmed, separators)))
        {
            trimmed = trimmed[..^1];
        }

        return trimmed;
    }

    private static bool EndsWithCurrentDirectory(string path, char[] separators) =>
        path[^1] == '.' && separators.Contains(path[^2]);

    // What stands before a Windows path's root: a drive or a share, either also after \\?\ or, for a device, \\.\. Measured: a share
    // named without \\?\ has a root even when no separator follows it.
    [GeneratedRegex(@"^(?:[\\/]{2}[?.][\\/](?:UNC[\\/][^\\/]+[\\/])?[^\\/]+|(?<share>[\\/]{2}[^\\/]+[\\/][^\\/]+)|[A-Za-z]:)", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex Volume();
}
