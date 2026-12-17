using System.Globalization;
using System.Text;
using Snip.Fd.Options;
using Snip.Fd.Output;

namespace Snip.Fd;

/// <summary>Turns fd's search paths into the walk's roots, as fd 10.5.2 shows them.</summary>
internal static class FdSearchRoots
{
    /// <summary>
    /// Checks each search path (the working directory when none is given) and returns the roots to walk.
    /// A path that is not a directory is reported and left out. The working directory, given as <c>.</c>,
    /// walks as an empty root so its results carry no <c>./</c>, except with <c>-0</c>, where fd keeps <c>./</c>.
    /// </summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="workingDirectory">The full path relative search paths start from.</param>
    /// <param name="error">Where a path that is not a directory is reported.</param>
    /// <returns>The roots, in the order given.</returns>
    public static List<string> Resolve(FdOptions options, string workingDirectory, TextWriter error)
    {
        IReadOnlyList<string> given = options.SearchPaths.Count == 0 ? ["."] : options.SearchPaths;
        List<string> roots = [];
        foreach (string path in given)
        {
            if (Directory.Exists(Path.Combine(workingDirectory, path)))
            {
                roots.Add(Shown(path, options, workingDirectory));
            }
            else
            {
                error.Write($"[fd error]: Search path {RustDebugQuoted(path)} is not a directory.\n");
            }
        }

        return roots;
    }

    private static string Shown(string path, FdOptions options, string workingDirectory)
    {
        if (options.AbsolutePath)
        {
            return FdAbsolutePath.Resolve(workingDirectory, path, Path.DirectorySeparatorChar);
        }

        return IsCurrentDirectory(path) ? (options.NullSeparator ? "./" : string.Empty) : path;
    }

    private static bool IsCurrentDirectory(string path) => path.TrimEnd('/', Path.DirectorySeparatorChar) == ".";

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
