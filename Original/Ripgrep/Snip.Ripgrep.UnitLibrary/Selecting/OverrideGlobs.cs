using Snip.Globset;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// ripgrep's <c>-g</c> and <c>--iglob</c> globs. The last glob that matches a path decides: one with a leading <c>!</c>
/// rejects it and any other selects it. A file that none matches is rejected when there is a glob without <c>!</c>.
/// Each value is read as a line of an ignore file, so one that starts with <c>#</c> or is blank adds no glob.
/// </summary>
internal sealed class OverrideGlobs
{
    private static readonly GlobOptions StrictOptions = new() { LiteralSeparator = true, Rules = GlobRules.Ripgrep16 };

    private readonly List<(GitignoreGlob Glob, bool Rejects)> globs = [];
    private readonly string root;
    private readonly bool isWindows;
    private bool selectsAny;

    /// <summary>Parses the globs.</summary>
    /// <param name="patterns">The <c>-g</c> values, in order.</param>
    /// <param name="caseInsensitivePatterns">The <c>--iglob</c> values, in order; they come after every <c>-g</c>.</param>
    /// <param name="allCaseInsensitive">Whether <c>-g</c> ignores case too (<c>--glob-case-insensitive</c>).</param>
    /// <param name="workingDirectory">The full path of the directory that anchored globs start from.</param>
    /// <param name="isWindows">Whether a backslash beside <c>**</c> separates, as rg reads it on Windows (ADR-0518).</param>
    /// <exception cref="RipgrepStoppedException">A glob is not valid.</exception>
    public OverrideGlobs(IEnumerable<string> patterns, IEnumerable<string> caseInsensitivePatterns, bool allCaseInsensitive, string workingDirectory, bool isWindows)
    {
        this.isWindows = isWindows;
        root = Normalized(workingDirectory).TrimEnd('/') + "/";
        foreach (string pattern in patterns)
        {
            Add(pattern, allCaseInsensitive);
        }

        foreach (string pattern in caseInsensitivePatterns)
        {
            Add(pattern, caseInsensitive: true);
        }
    }

    /// <summary>Judges one path.</summary>
    /// <param name="path">The path, as the walk gives it.</param>
    /// <param name="isDirectory">Whether it is a directory.</param>
    public OverrideVerdict Judge(string path, bool isDirectory)
    {
        if (globs.Count == 0)
        {
            return OverrideVerdict.NoOpinion;
        }

        int last = FindLastMatch(path, isDirectory);
        if (last >= 0)
        {
            return globs[last].Rejects ? OverrideVerdict.Rejected : OverrideVerdict.Selected;
        }

        return selectsAny && !isDirectory ? OverrideVerdict.Rejected : OverrideVerdict.NoOpinion;
    }

    /// <summary>The glob that makes <see cref="Judge"/> answer as it does, for <c>--debug</c>; null when it has no opinion.</summary>
    /// <param name="path">The path, as the walk gives it.</param>
    /// <param name="isDirectory">Whether it is a directory.</param>
    public EntryDecision? Explain(string path, bool isDirectory)
    {
        OverrideVerdict verdict = Judge(path, isDirectory);
        if (verdict == OverrideVerdict.NoOpinion)
        {
            return null;
        }

        int last = FindLastMatch(path, isDirectory);
        string rule = last >= 0 ? MatchText.ForOverride(globs[last].Glob, globs[last].Rejects) : MatchText.NoOverride;
        return new EntryDecision(verdict == OverrideVerdict.Rejected, rule);
    }

    private void Add(string value, bool caseInsensitive)
    {
        string line = WithoutUnescapedTrailingSpaces(value);
        if (line.Length == 0 || line[0] == '#')
        {
            return;
        }

        bool rejects = line[0] == '!';
        GitignoreGlob glob = Parse(rejects ? line[1..] : line, line, caseInsensitive);
        if (!glob.IsBlank)
        {
            globs.Add((glob, rejects));
            selectsAny |= !rejects;
        }
    }

    private int FindLastMatch(string path, bool isDirectory)
    {
        string relative = Relative(Normalized(path));
        return globs.FindLastIndex(entry => entry.Glob.IsMatch(relative, isDirectory));
    }

    private GitignoreGlob Parse(string pattern, string shown, bool caseInsensitive)
    {
        try
        {
            // An ignore file reads a "[" that nothing closes as itself; -g refuses it, so it is parsed strictly first.
            _ = Glob.Parse(pattern, StrictOptions with { BackslashIsSeparatorBesideDoubleStar = isWindows });
            return GitignoreGlob.Parse(pattern, caseInsensitive, GlobRules.Ripgrep16, backslashIsSeparatorBesideDoubleStar: isWindows);
        }
        catch (GlobSyntaxException problem)
        {
            throw RipgrepStoppedException.FromRipgrep(GlobErrorText.Format(shown, problem));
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
