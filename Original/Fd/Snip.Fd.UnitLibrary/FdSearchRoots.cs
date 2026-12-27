using System.Globalization;
using System.Text;
using Snip.Fd.Options;
using Snip.Fd.Output;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Turns fd's search paths into the walk's roots, as fd 10.5.2 shows them.</summary>
internal static class FdSearchRoots
{
    private const string CurrentDirectory = "./";

    private const string Dash = "-";

    private const string ExactPrefix = @"\\?\";

    private const string ExactNetworkPrefix = @"\\?\UNC\";

    /// <summary>
    /// Checks each search path (the working directory when none is given) and returns the roots to walk.
    /// A path that is not a directory is reported and left out. The working directory, however it is spelt,
    /// walks as <c>./</c>, which fd's errors always show and its results show when a search path is given.
    /// A path of <c>-</c> walks as <c>.\-</c> (<c>./-</c> on Unix), so that no result starts with a dash; any other
    /// path is walked as given, <c>-d</c> too.
    /// </summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="workingDirectory">The full path relative search paths start from.</param>
    /// <param name="error">Where a path that is not a directory is reported.</param>
    /// <returns>The roots, in the order given.</returns>
    public static List<string> Resolve(FdOptions options, string workingDirectory, TextWriter error)
    {
        IReadOnlyList<string> given = options.SearchPaths.Count == 0 ? [CurrentDirectory] : options.SearchPaths;
        List<string> roots = [];
        foreach (string path in given)
        {
            if (FdPathFiles.IsSearchDirectory(FdBaseDirectory.OnDisk(path, workingDirectory)))
            {
                roots.Add(Shown(path, options, workingDirectory));
            }
            else
            {
                error.Write($"[fd error]: Search path {RustDebugQuoted(FdShownPath.Of(path, OperatingSystem.IsWindows()))} is not a directory.\n");
            }
        }

        return roots;
    }

    private static string Shown(string path, FdOptions options, string workingDirectory)
    {
        if (options.AbsolutePath)
        {
            return FdPathFiles.AbsoluteSearchRoot(workingDirectory, path);
        }

        if (path == Dash)
        {
            return "." + Path.DirectorySeparatorChar + Dash;
        }

        return IsCurrentDirectory(path) ? CurrentDirectory : path;
    }

    /// <summary>
    /// The absolute root <c>-a</c> makes of the path's text; off Windows <see cref="FdPathFiles.AbsoluteSearchRoot"/> uses it only when
    /// the system gives no real path. On Windows it is the path Windows makes of the one given: without dots and spaces at the
    /// end of its name, and ending in a separator when the path given does, which only an error about the root itself shows. A
    /// path behind <c>\\?\</c> loses that prefix and nothing else (measured).
    /// </summary>
    /// <param name="workingDirectory">The full path relative search paths start from.</param>
    /// <param name="path">The search path as given.</param>
    /// <param name="isWindows">Whether the paths are those of Windows.</param>
    /// <returns>The root.</returns>
    internal static string AbsoluteRoot(string workingDirectory, string path, bool isWindows)
    {
        if (!isWindows)
        {
            return FdAbsolutePath.Resolve(workingDirectory, path, '/');
        }

        if (path.StartsWith(ExactNetworkPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return string.Concat(@"\\", path.AsSpan(ExactNetworkPrefix.Length));
        }

        return path.StartsWith(ExactPrefix, StringComparison.Ordinal) ? path[ExactPrefix.Length..] : FullPathWithShortNamesKept(path, workingDirectory);
    }

    // .NET asks the disk for the long name of WORKFO~1, which fd keeps (ADR-0389), only where it sees a ~. No name holds a *.
    private static string FullPathWithShortNamesKept(string path, string workingDirectory) =>
        ListedPath.FromWorkingDirectory(path.Replace('~', '*'), workingDirectory.Replace('~', '*')).Replace('*', '~');

    // As Rust compares paths: ".", "./", ".//" and "./." are all the current directory.
    private static bool IsCurrentDirectory(string path) =>
        path.StartsWith('.') && path.Split('/', Path.DirectorySeparatorChar).All(component => component is "" or ".");

    /// <summary>
    /// The path in double quotes as Rust's <c>Debug</c> shows it, which fd uses on every platform:
    /// backslashes and quotes doubled up with a backslash, tab, carriage return and line feed named,
    /// and any other control character written as <c>\u{hex}</c>.
    /// </summary>
    /// <param name="path">The search path as given.</param>
    /// <returns>The quoted path.</returns>
    internal static string RustDebugQuoted(string path)
    {
        StringBuilder quoted = new("\"");
        foreach (char character in path)
        {
            _ = quoted.Append(Escaped(character));
        }

        return quoted.Append('"').ToString();
    }

    private static readonly Dictionary<char, string> NamedEscapes = new()
    {
        ['\\'] = "\\\\",
        ['"'] = "\\\"",
        ['\t'] = "\\t",
        ['\r'] = "\\r",
        ['\n'] = "\\n",
    };

    private static string Escaped(char character)
    {
        if (NamedEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return char.IsControl(character)
            ? string.Create(CultureInfo.InvariantCulture, $"\\u{{{(int)character:x}}}")
            : character.ToString();
    }
}
