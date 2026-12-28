using Snip.Globset;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Which files <c>--pre</c> runs on, as ripgrep's <c>--pre-glob</c> override globs decide: with no glob, every file; otherwise
/// the last glob matching the path decides, a <c>!</c> glob excluding the file and any other including it, and a file no glob
/// matches is included only when every glob is a <c>!</c> glob. A glob without a <c>/</c> matches the file name at any depth.
/// Each value is read as ripgrep 16.0.0 reads a line of an ignore file: trailing spaces are dropped unless a backslash escapes
/// the first of them, and a value that starts with <c>#</c>, or is empty or <c>/</c> once its <c>!</c> is removed, adds no
/// glob. Unlike in an ignore file, a <c>[</c> that no <c>]</c> closes is an error.
/// </summary>
internal sealed class PreprocessorGlobs
{
    private static readonly GlobOptions StrictOptions = new() { LiteralSeparator = true, Rules = GlobRules.Ripgrep16 };

    private readonly List<(GitignoreGlob Glob, bool Excludes)> globs = [];
    private readonly string root;
    private readonly bool isWindows;

    /// <summary>Parses the globs.</summary>
    /// <param name="patterns">The <c>--pre-glob</c> values, in order.</param>
    /// <param name="workingDirectory">The directory the globs are anchored to: ripgrep's current directory.</param>
    /// <param name="isWindows">Whether a backslash beside <c>**</c> separates, as rg reads it on Windows (ADR-0518).</param>
    /// <exception cref="GlobSyntaxException">
    /// A glob is not valid. The exception is the first such value's, and its pattern is that value with any <c>!</c> but without
    /// the trailing spaces, as ripgrep names it.
    /// </exception>
    public PreprocessorGlobs(IReadOnlyList<string> patterns, string workingDirectory, bool isWindows)
    {
        this.isWindows = isWindows;
        root = Normalized(workingDirectory).TrimEnd('/') + "/";
        foreach (string pattern in patterns)
        {
            Add(WithoutUnescapedTrailingSpaces(pattern));
        }
    }

    /// <summary>Whether <c>--pre</c> runs on <paramref name="path"/>.</summary>
    /// <param name="path">The file, as the search names it.</param>
    /// <returns>True when the preprocessor runs on the file.</returns>
    public bool Selects(string path)
    {
        if (globs.Count == 0)
        {
            return true;
        }

        string relative = Relative(Normalized(path));
        int last = globs.FindLastIndex(entry => entry.Glob.IsMatch(relative, isDirectory: false));
        return last < 0 ? globs.TrueForAll(entry => entry.Excludes) : !globs[last].Excludes;
    }

    private void Add(string line)
    {
        if (line.StartsWith('#'))
        {
            return;
        }

        bool excludes = line.StartsWith('!');
        string pattern = excludes ? line[1..] : line;
        ParseStrictly(pattern, line);
        GitignoreGlob glob = GitignoreGlob.Parse(pattern, rules: GlobRules.Ripgrep16, backslashIsSeparatorBesideDoubleStar: isWindows);
        if (!glob.IsBlank)
        {
            globs.Add((glob, excludes));
        }
    }

    // GitignoreGlob reads a "[" that nothing closes as itself, so the value is parsed strictly first: without its "!", which
    // would keep a "**" from starting it. rg names a value with its "!", so one that fails is parsed again with it on.
    private void ParseStrictly(string pattern, string line)
    {
        GlobOptions options = StrictOptions with { BackslashIsSeparatorBesideDoubleStar = isWindows };
        _ = Glob.Parse(IsValid(pattern, options) ? pattern : line, options);
    }

    private static bool IsValid(string pattern, GlobOptions options)
    {
        try
        {
            _ = Glob.Parse(pattern, options);
            return true;
        }
        catch (GlobSyntaxException)
        {
            return false;
        }
    }

    private static string WithoutUnescapedTrailingSpaces(string line)
    {
        string trimmed = line.TrimEnd(' ');
        int backslashes = trimmed.Length - trimmed.TrimEnd('\\').Length;
        return trimmed.Length < line.Length && int.IsOddInteger(backslashes) ? trimmed + " " : trimmed;
    }

    private static string Normalized(string path) => path.Replace(Path.DirectorySeparatorChar, '/');

    private string Relative(string path)
    {
        if (path.StartsWith("./", StringComparison.Ordinal))
        {
            return path[2..];
        }

        return path.StartsWith(root, StringComparison.Ordinal) ? path[root.Length..] : path;
    }
}
