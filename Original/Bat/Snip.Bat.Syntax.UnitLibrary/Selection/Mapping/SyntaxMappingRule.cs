using Snip.Globset;

namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>One of bat's syntax mapping rules: a glob, compiled as bat's globset does with a literal separator
/// (<c>*</c>, <c>?</c> never match <c>/</c>; <c>**/</c>, <c>/**/</c> and <c>/**</c> span folders), and its target.
/// A backslash escapes the next character where it is not a path separator, as globset's default is.</summary>
public sealed class SyntaxMappingRule
{
    private readonly Glob pattern;

    /// <summary>Compiles a rule whose backslashes escape as globset's default on this platform does: on Windows,
    /// where a backslash separates folders, it is an ordinary character.</summary>
    /// <param name="glob">The glob as written, environment variables already substituted.</param>
    /// <param name="kind">What the rule does with a path its glob matches.</param>
    /// <param name="syntaxName">The syntax a <see cref="SyntaxMappingTargetKind.MapTo"/> rule names; otherwise <see langword="null"/>.</param>
    /// <param name="caseSensitive">Whether the glob matches case-sensitively; bat's default is not.</param>
    /// <exception cref="GlobSyntaxException">The glob does not parse.</exception>
    public SyntaxMappingRule(string glob, SyntaxMappingTargetKind kind, string? syntaxName, bool caseSensitive)
        : this(glob, kind, syntaxName, caseSensitive, BackslashEscapesOnThisPlatform)
    {
    }

    /// <summary>Compiles a rule.</summary>
    /// <param name="glob">The glob as written, environment variables already substituted.</param>
    /// <param name="kind">What the rule does with a path its glob matches.</param>
    /// <param name="syntaxName">The syntax a <see cref="SyntaxMappingTargetKind.MapTo"/> rule names; otherwise <see langword="null"/>.</param>
    /// <param name="caseSensitive">Whether the glob matches case-sensitively; bat's default is not.</param>
    /// <param name="backslashEscapes">Whether a backslash makes the next character literal.</param>
    /// <exception cref="GlobSyntaxException">The glob does not parse.</exception>
    public SyntaxMappingRule(string glob, SyntaxMappingTargetKind kind, string? syntaxName, bool caseSensitive, bool backslashEscapes)
    {
        ArgumentNullException.ThrowIfNull(glob);
        Glob = glob;
        Kind = kind;
        SyntaxName = syntaxName;
        GlobOptions options = new() { CaseInsensitive = !caseSensitive, LiteralSeparator = true, BackslashEscapes = backslashEscapes };
        pattern = Snip.Globset.Glob.Parse(glob, options);
    }

    /// <summary>Whether globset escapes with a backslash on this platform: everywhere but where it separates folders.</summary>
    public static bool BackslashEscapesOnThisPlatform { get; } = Path.DirectorySeparatorChar != '\\';

    /// <summary>The glob as written, environment variables already substituted.</summary>
    public string Glob { get; }

    /// <summary>What the rule does with a path its glob matches.</summary>
    public SyntaxMappingTargetKind Kind { get; }

    /// <summary>The syntax a <see cref="SyntaxMappingTargetKind.MapTo"/> rule names; otherwise <see langword="null"/>.</summary>
    public string? SyntaxName { get; }

    /// <summary>Whether the glob matches a path, or the path's file name, as bat tries both.</summary>
    /// <param name="path">The path, with <c>/</c> between folders.</param>
    /// <returns><see langword="true"/> when either matches.</returns>
    public bool Matches(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return MatchesWhole(path) || MatchesWhole(path[(path.LastIndexOf('/') + 1)..]);
    }

    /// <summary>Whether the glob matches the whole of a path, file name and folders together.</summary>
    /// <param name="path">The path, with <c>/</c> between folders.</param>
    /// <returns><see langword="true"/> when it matches.</returns>
    internal bool MatchesWhole(string path) => pattern.IsMatch(path);
}
