using Snip.Globset;

namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>bat's SyntaxMapping: the <c>--map-syntax</c> rules, the builtin rules after them, and the ignored
/// suffixes, which together say what a path maps to before any syntax is looked up by name.</summary>
public sealed class SyntaxMapping
{
    private const string InvalidMappingMessage =
        "Invalid syntax mapping. The format of the -m/--map-syntax option is '<glob-pattern>:<syntax-name>'. For example: '*.cpp:C++'.";

    private const string VerbatimUncPrefix = "//?/UNC/";
    private const string VerbatimPrefix = "//?/";

    /// <summary>Holds the rules, custom first, and the ignored suffixes.</summary>
    /// <param name="customRules">The <c>--map-syntax</c> rules, the one tried first first.</param>
    /// <param name="builtinRules">bat's builtin rules, in bat's order.</param>
    /// <param name="ignoredSuffixes">The ignored suffixes.</param>
    /// <param name="backslashSeparates">Whether a backslash separates folders, as on Windows.</param>
    public SyntaxMapping(IReadOnlyList<SyntaxMappingRule> customRules, IReadOnlyList<SyntaxMappingRule> builtinRules, IgnoredSuffixes ignoredSuffixes, bool backslashSeparates)
    {
        ArgumentNullException.ThrowIfNull(customRules);
        ArgumentNullException.ThrowIfNull(builtinRules);
        ArgumentNullException.ThrowIfNull(ignoredSuffixes);
        Rules = [.. customRules, .. builtinRules];
        IgnoredSuffixes = ignoredSuffixes;
        BackslashSeparates = backslashSeparates;
    }

    /// <summary>Every rule in the order tried: the <c>--map-syntax</c> rules, then the builtin ones.</summary>
    public IReadOnlyList<SyntaxMappingRule> Rules { get; }

    /// <summary>The suffixes stripped before a path is tried again.</summary>
    public IgnoredSuffixes IgnoredSuffixes { get; }

    /// <summary>Whether a backslash separates folders, as on Windows.</summary>
    public bool BackslashSeparates { get; }

    /// <summary>Builds bat's mapping from its options, as bat's app.rs does: each <c>--ignored-suffix</c> added in
    /// order, and the <c>--map-syntax</c> values (<c>glob:syntax</c>, split at the last colon) so that a later one
    /// wins over an earlier one.</summary>
    /// <param name="mapSyntax">The <c>--map-syntax</c> values in the order given.</param>
    /// <param name="ignoredSuffixes">The <c>--ignored-suffix</c> values in the order given.</param>
    /// <param name="builtinRules">bat's builtin rules (<see cref="BatBuiltinMappings.Common"/>).</param>
    /// <param name="backslashSeparates">Whether a backslash separates folders and so never escapes in a glob, as on Windows.</param>
    /// <returns>The mapping.</returns>
    /// <exception cref="SyntaxSelectionException">A value has no colon, or its glob does not parse; the message is bat's.</exception>
    public static SyntaxMapping FromOptions(IReadOnlyList<string> mapSyntax, IReadOnlyList<string> ignoredSuffixes, IReadOnlyList<SyntaxMappingRule> builtinRules, bool backslashSeparates)
    {
        ArgumentNullException.ThrowIfNull(mapSyntax);
        ArgumentNullException.ThrowIfNull(ignoredSuffixes);
        IgnoredSuffixes suffixes = new();
        foreach (string suffix in ignoredSuffixes)
        {
            suffixes.Add(suffix);
        }

        List<SyntaxMappingRule> custom = [.. mapSyntax.Reverse().Select(value => ParseMapSyntax(value, backslashSeparates))];
        return new SyntaxMapping(custom, builtinRules, suffixes, backslashSeparates);
    }

    /// <summary>The first rule whose glob matches the path, the path without a Windows verbatim prefix, or the file
    /// name; failing that, the same for the path with an ignored suffix stripped from its file name (bat's get_syntax_for).</summary>
    /// <param name="path">The path, absolute as bat makes it.</param>
    /// <returns>The rule, or <see langword="null"/> when none matches.</returns>
    public SyntaxMappingRule? FindRule(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return FindRuleForNormalized(BatPath.Normalize(path, BackslashSeparates));
    }

    private static SyntaxMappingRule ParseMapSyntax(string value, bool backslashSeparates)
    {
        int colon = value.LastIndexOf(':');
        if (colon < 0)
        {
            throw new SyntaxSelectionException(InvalidMappingMessage);
        }

        string glob = value[..colon];
        try
        {
            return new SyntaxMappingRule(glob, SyntaxMappingTargetKind.MapTo, value[(colon + 1)..], caseSensitive: false, backslashEscapes: !backslashSeparates);
        }
        catch (GlobSyntaxException error)
        {
            throw new SyntaxSelectionException(GlobErrorText.Format(error), error);
        }
    }

    private SyntaxMappingRule? FindRuleForNormalized(string path)
    {
        string? simplified = BackslashSeparates ? WithoutVerbatimPrefix(path) : null;
        string? fileName = BatPath.FileName(path);
        SyntaxMappingRule? rule = Rules.FirstOrDefault(candidate => MatchesAny(candidate, path, simplified, fileName));
        if (rule is not null || fileName is null || !IgnoredSuffixes.TryStrip(fileName, out string stripped))
        {
            return rule;
        }

        return FindRuleForNormalized(BatPath.FileName(stripped) is null ? stripped : BatPath.WithFileName(path, stripped));
    }

    private static bool MatchesAny(SyntaxMappingRule rule, string path, string? simplified, string? fileName)
        => rule.MatchesWhole(path)
            || (simplified is not null && rule.MatchesWhole(simplified))
            || (fileName is not null && rule.MatchesWhole(fileName));

    private static string? WithoutVerbatimPrefix(string path)
    {
        if (path.StartsWith(VerbatimUncPrefix, StringComparison.Ordinal))
        {
            return "//" + path[VerbatimUncPrefix.Length..];
        }

        return path.StartsWith(VerbatimPrefix, StringComparison.Ordinal) ? path[VerbatimPrefix.Length..] : null;
    }
}
