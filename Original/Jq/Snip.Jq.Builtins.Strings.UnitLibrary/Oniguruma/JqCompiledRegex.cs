using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// A translated pattern compiled for .NET, with the anchored forms the search needs for jq's <c>n</c> and <c>l</c>
/// modifiers and for the positions inside a character that Oniguruma searches from. The last few hundred compiled
/// patterns are kept, as a jq program usually tests one pattern against every input.
/// </summary>
internal sealed class JqCompiledRegex
{
    private const int MostCached = 256;
    private static readonly ConcurrentDictionary<(string Pattern, bool Extended, RegexOptions Options), JqCompiledRegex> Cache = new();
    private readonly string pattern;
    private readonly RegexOptions options;
    private readonly ConcurrentDictionary<int, Regex> endingBefore = new();
    private readonly Lazy<Regex> anchored;
    private readonly Lazy<Regex> anchoredNotEmpty;

    private JqCompiledRegex(JqOnigurumaPattern translation, RegexOptions options)
    {
        pattern = translation.Pattern;
        this.options = options;
        GroupNames = translation.GroupNames;
        Search = Compile(pattern, options);
        anchored = new(() => new Regex($@"\G(?:{pattern})", options));
        anchoredNotEmpty = new(() => new Regex($@"\G(?:{pattern})(?!\G)", options));
    }

    /// <summary>Gets each capturing group's name, or null when unnamed, group 1 first.</summary>
    public IReadOnlyList<string?> GroupNames { get; }

    /// <summary>Gets the pattern as it searches forward from a position.</summary>
    public Regex Search { get; }

    /// <summary>Gets the pattern matching only at the position a search starts from.</summary>
    public Regex Anchored => anchored.Value;

    /// <summary>Gets the pattern matching only a non-empty text at the position a search starts from.</summary>
    public Regex AnchoredNotEmpty => anchoredNotEmpty.Value;

    /// <summary>Compiles a pattern, or finds it compiled.</summary>
    /// <param name="pattern">The Oniguruma pattern.</param>
    /// <param name="modifiers">The modifiers it is compiled with.</param>
    /// <returns>The compiled pattern.</returns>
    /// <exception cref="Evaluator.Engine.JqError">The pattern does not compile.</exception>
    public static JqCompiledRegex For(string pattern, JqRegexModifiers modifiers)
    {
        (string, bool, RegexOptions) key = (pattern, modifiers.Extended, modifiers.Options);
        if (Cache.TryGetValue(key, out JqCompiledRegex? compiled))
        {
            return compiled;
        }

        if (Cache.Count >= MostCached)
        {
            Cache.Clear();
        }

        compiled = new JqCompiledRegex(JqOnigurumaPattern.Translate(pattern, modifiers.Extended), modifiers.Options);
        Cache[key] = compiled;
        return compiled;
    }

    /// <summary>Gets the pattern matching only at the search's start and ending a number of characters before the end.</summary>
    /// <param name="remaining">The UTF-16 code units the match must leave after it.</param>
    /// <returns>The pattern.</returns>
    public Regex EndingBefore(int remaining)
    {
        return endingBefore.GetOrAdd(
            remaining,
            count => new Regex($@"\G(?:{pattern})(?=[\s\S]{{{count.ToString(CultureInfo.InvariantCulture)}}}\z)", options));
    }

    private static Regex Compile(string pattern, RegexOptions options)
    {
        try
        {
            return new Regex(pattern, options);
        }
        catch (RegexParseException exception)
        {
            throw JqRegexFailure.Of(exception);
        }
    }
}
