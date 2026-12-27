namespace Snip.Globset;

/// <summary>
/// The glob of one ignore-file line, matched by gitignore's rules against paths relative to that file's directory:
/// <list type="bullet">
/// <item>A trailing <c>/</c> restricts it to directories.</item>
/// <item>A <c>/</c> anywhere else, a leading one included, anchors it to the ignore file's directory; without one it matches at any depth.</item>
/// <item><c>*</c> and <c>?</c> never match <c>/</c>.</item>
/// <item>A <c>[...]</c> class matches <c>/</c> only under <see cref="GlobRules.BeforeRipgrep16"/>.</item>
/// <item>A <c>[</c> that no <c>]</c> closes matches itself.</item>
/// </list>
/// The ignore-file reader removes the line's other syntax first: blank lines (an empty pattern here matches every
/// path), comments, a leading <c>!</c> and trailing blanks.
/// It matches the named path only: a caller that skips an ignored directory skips what is below it.
/// </summary>
public sealed class GitignoreGlob
{
    private readonly Glob _glob;

    private GitignoreGlob(string pattern, Glob glob, bool isAnchored, bool isDirectoryOnly)
    {
        Pattern = pattern;
        _glob = glob;
        IsAnchored = isAnchored;
        IsDirectoryOnly = isDirectoryOnly;
    }

    /// <summary>The pattern as it was given to <see cref="Parse"/>.</summary>
    public string Pattern { get; }

    /// <summary>
    /// Whether the pattern is empty but for a leading slash. ripgrep 16.0.0 adds no rule for such a <c>-g</c> glob, so
    /// <c>-g /</c> alone lists every file, while 15.1.0 added one for <c>/</c> that matched nothing.
    /// </summary>
    public bool IsBlank => Pattern is "" or "/";

    /// <summary>Whether the pattern matches only from the ignore file's directory, rather than at any depth.</summary>
    public bool IsAnchored { get; }

    /// <summary>Whether the pattern matches only directories.</summary>
    public bool IsDirectoryOnly { get; }

    /// <summary>Parses <paramref name="pattern"/>.</summary>
    /// <param name="pattern">The pattern, without the line's <c>!</c> or trailing blanks.</param>
    /// <param name="caseInsensitive">Whether ASCII letters match in either case.</param>
    /// <param name="rules">Which upstream releases' globs to follow.</param>
    /// <param name="backslashIsSeparatorBesideDoubleStar">As <see cref="GlobOptions.BackslashIsSeparatorBesideDoubleStar"/>. A <c>**\</c> does not anchor the pattern.</param>
    /// <exception cref="GlobSyntaxException"><paramref name="pattern"/> is not a valid glob.</exception>
    public static GitignoreGlob Parse(
        string pattern,
        bool caseInsensitive = false,
        GlobRules rules = GlobRules.BeforeRipgrep16,
        bool backslashIsSeparatorBesideDoubleStar = false)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        bool hasLeadingSlash = pattern.StartsWith('/');
        string glob = hasLeadingSlash ? pattern[1..] : pattern;
        bool isDirectoryOnly = glob.EndsWith('/');
        if (isDirectoryOnly)
        {
            glob = WithoutTrailingSlash(glob);
        }

        bool isAnchored = hasLeadingSlash || glob.Contains('/');
        GlobOptions options = new()
        {
            CaseInsensitive = caseInsensitive,
            LiteralSeparator = true,
            UnclosedClassIsLiteral = true,
            Rules = rules,
            BackslashIsSeparatorBesideDoubleStar = backslashIsSeparatorBesideDoubleStar,
        };
        try
        {
            return new GitignoreGlob(pattern, Glob.Parse(isAnchored ? glob : "**/" + glob, options), isAnchored, isDirectoryOnly);
        }
        catch (GlobSyntaxException exception)
        {
            // Name the pattern the ignore file holds, not the glob made from it.
            throw new GlobSyntaxException(pattern, exception.Error, exception.InvalidRange);
        }
    }

    /// <summary>Whether the pattern matches <paramref name="path"/>.</summary>
    /// <param name="path">The path relative to the ignore file's directory, separated by <c>/</c>, with no leading or trailing <c>/</c>.</param>
    /// <param name="isDirectory">Whether the path is a directory.</param>
    public bool IsMatch(string path, bool isDirectory)
    {
        ArgumentNullException.ThrowIfNull(path);
        return (isDirectory || !IsDirectoryOnly) && _glob.IsMatch(path);
    }

    /// <summary>Removes the trailing slash, and the backslash that escaped it when there is one: an escaped slash is still a slash.</summary>
    private static string WithoutTrailingSlash(string glob)
    {
        string trimmed = glob[..^1];
        return trimmed.EndsWith('\\') ? trimmed[..^1] : trimmed;
    }
}
