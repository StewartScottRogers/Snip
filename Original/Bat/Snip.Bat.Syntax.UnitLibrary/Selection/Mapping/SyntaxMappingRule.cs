using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>One of bat's syntax mapping rules: a glob, compiled as bat's globset does with a literal separator
/// (<c>*</c> and <c>?</c> never match <c>/</c>; <c>**/</c>, <c>/**/</c> and <c>/**</c> span folders), and its target.
/// Every other character of the glob is literal: bat's builtin globs use no character classes or alternatives.</summary>
public sealed class SyntaxMappingRule
{
    private readonly Regex pattern;

    /// <summary>Compiles a rule.</summary>
    /// <param name="glob">The glob as written, environment variables already substituted.</param>
    /// <param name="kind">What the rule does with a path its glob matches.</param>
    /// <param name="syntaxName">The syntax a <see cref="SyntaxMappingTargetKind.MapTo"/> rule names; otherwise <see langword="null"/>.</param>
    /// <param name="caseSensitive">Whether the glob matches case-sensitively; bat's default is not.</param>
    public SyntaxMappingRule(string glob, SyntaxMappingTargetKind kind, string? syntaxName, bool caseSensitive)
    {
        ArgumentNullException.ThrowIfNull(glob);
        Glob = glob;
        Kind = kind;
        SyntaxName = syntaxName;
        RegexOptions options = RegexOptions.CultureInvariant | (caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase);
        pattern = new Regex(TranslateGlob(glob), options);
    }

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
        return pattern.IsMatch(path) || pattern.IsMatch(path[(path.LastIndexOf('/') + 1)..]);
    }

    private static string TranslateGlob(string glob)
    {
        StringBuilder regex = new("^");
        int position = 0;
        while (position < glob.Length)
        {
            position = AppendToken(glob, position, regex);
        }

        return regex.Append('$').ToString();
    }

    private static int AppendToken(string glob, int position, StringBuilder regex)
    {
        int globstar = GlobstarLength(glob, position);
        if (globstar > 0)
        {
            regex.Append(globstar == 3 ? "(?:.*/)?" : ".*");
            return position + globstar;
        }

        regex.Append(TranslateCharacter(glob[position]));
        return position + 1;
    }

    // A "**" that fills a whole path component: 3 when a "/" follows it ("**/"), 2 when it ends the glob, else 0.
    private static int GlobstarLength(string glob, int position)
    {
        bool startsComponent = position == 0 || glob[position - 1] == '/';
        if (!startsComponent || string.CompareOrdinal(glob, position, "**", 0, 2) != 0)
        {
            return 0;
        }

        return position + 2 == glob.Length ? 2 : glob[position + 2] == '/' ? 3 : 0;
    }

    private static string TranslateCharacter(char character) => character switch
    {
        '*' => "[^/]*",
        '?' => "[^/]",
        _ => Regex.Escape(character.ToString()),
    };
}
