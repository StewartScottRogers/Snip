using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// A translated pattern compiled for .NET, with the anchored forms the search needs for jq's <c>n</c> and <c>l</c>
/// modifiers and for the positions inside a character that Oniguruma searches from. The last few hundred compiled
/// patterns are kept, as a jq program usually tests one pattern against every input. What .NET would not match
/// rightly is written another way (ADR-0441), once .NET has parsed the pattern and any mistake in it is reported.
/// </summary>
internal sealed class JqCompiledRegex
{
    private const int MostCached = 256;
    private static readonly ConcurrentDictionary<(string Pattern, bool Extended, RegexOptions Options, TimeSpan Limit), JqCompiledRegex> Cache = new();
    private readonly JqOnigurumaPattern translation;
    private readonly string pattern;
    private readonly RegexOptions options;
    private readonly ConcurrentDictionary<int, Regex> endingBefore = new();
    private readonly Lazy<Regex> anchored;
    private readonly Lazy<Regex> anchoredNotEmpty;

    private JqCompiledRegex(JqOnigurumaPattern translation, RegexOptions options, TimeSpan limit)
    {
        this.translation = translation;
        Limit = limit;
        this.options = options;
        GroupNames = translation.GroupNames;
        Regex written = Compile(translation.Pattern, options, limit);
        pattern = BoundaryRepetitionRewriter.Rewrite(translation.Pattern, options);
        Search = pattern == translation.Pattern ? written : new Regex(pattern, options, limit);
        anchored = new(() => new Regex($@"\G(?:{pattern})", options, limit));
        anchoredNotEmpty = new(() => new Regex($@"\G(?:{pattern})(?!\G)", options, limit));
    }

    /// <summary>Gets how long one match may take before it raises <see cref="RegexMatchTimeoutException"/>.</summary>
    public TimeSpan Limit { get; }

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
    /// <param name="limit">How long one match may take; <see cref="Regex.InfiniteMatchTimeout"/> for ever.</param>
    /// <returns>The compiled pattern.</returns>
    /// <exception cref="Evaluator.Engine.JqError">The pattern does not compile.</exception>
    public static JqCompiledRegex For(string pattern, JqRegexModifiers modifiers, TimeSpan limit)
    {
        (string, bool, RegexOptions, TimeSpan) key = (pattern, modifiers.Extended, modifiers.Options, limit);
        if (Cache.TryGetValue(key, out JqCompiledRegex? compiled))
        {
            return compiled;
        }

        if (Cache.Count >= MostCached)
        {
            Cache.Clear();
        }

        compiled = new JqCompiledRegex(JqOnigurumaPattern.Translate(pattern, modifiers.Extended), modifiers.Options, limit);
        Cache[key] = compiled;
        return compiled;
    }

    /// <summary>Compiles the same pattern with another limit.</summary>
    /// <param name="limit">The limit.</param>
    /// <returns>The compiled pattern.</returns>
    public JqCompiledRegex WithLimit(TimeSpan limit) => new(translation, options, limit);

    /// <summary>Gets the pattern matching only at the search's start and ending a number of characters before the end.</summary>
    /// <param name="remaining">The UTF-16 code units the match must leave after it.</param>
    /// <returns>The pattern.</returns>
    public Regex EndingBefore(int remaining)
    {
        return endingBefore.GetOrAdd(
            remaining,
            count => new Regex($@"\G(?:{pattern})(?=[\s\S]{{{count.ToString(CultureInfo.InvariantCulture)}}}\z)", options, Limit));
    }

    private static Regex Compile(string pattern, RegexOptions options, TimeSpan limit)
    {
        try
        {
            return new Regex(pattern, options, limit);
        }
        catch (RegexParseException exception)
        {
            throw JqRegexFailure.Of(exception);
        }
    }
}
