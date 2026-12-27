namespace Snip.Globset;

/// <summary>How a <see cref="Glob"/> reads its pattern and compares it with a path.</summary>
public sealed record GlobOptions
{
    /// <summary>The default options: case-sensitive, wildcards cross <c>/</c>, a backslash escapes.</summary>
    public static GlobOptions Default { get; } = new();

    /// <summary>Whether ASCII letters match in either case. Letters outside ASCII always match exactly.</summary>
    public bool CaseInsensitive { get; init; }

    /// <summary>
    /// Whether <c>*</c> and <c>?</c> stop at <c>/</c>, as they do in ignore files. A recursive <c>**</c> still
    /// matches <c>/</c>, and so does a <c>[...]</c> class unless <see cref="Rules"/> is <see cref="GlobRules.Ripgrep16"/>.
    /// </summary>
    public bool LiteralSeparator { get; init; }

    /// <summary>Whether a backslash outside a <c>[...]</c> class makes the next character literal; when off it is an ordinary character.</summary>
    public bool BackslashEscapes { get; init; } = true;

    /// <summary>
    /// Whether a backslash beside <c>**</c> separates directories as <c>/</c> does, as ripgrep and fd read a glob on
    /// Windows: <c>**\</c> means <c>**/</c>, and a <c>**</c> after a backslash is as one after a slash. Every other
    /// backslash is read as <see cref="BackslashEscapes"/> says.
    /// </summary>
    public bool BackslashIsSeparatorBesideDoubleStar { get; init; }

    /// <summary>
    /// Whether an empty alternate matches the empty string, so <c>a{,b}</c> matches <c>a</c> and <c>ab</c>.
    /// When off, empty alternates are dropped, so <c>a{,b}</c> matches only <c>ab</c>.
    /// </summary>
    public bool EmptyAlternates { get; init; }

    /// <summary>
    /// Whether a <c>[</c> that no <c>]</c> closes matches itself, as in ignore files, so <c>a[*</c> matches any name
    /// that starts with <c>a[</c>. When off, it is an <see cref="GlobSyntaxError.UnclosedClass"/> error.
    /// </summary>
    public bool UnclosedClassIsLiteral { get; init; }

    /// <summary>Which upstream releases' globs to follow; <see cref="GlobRules.BeforeRipgrep16"/> by default.</summary>
    public GlobRules Rules { get; init; }
}
