using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep;

/// <summary>Collects the patterns of a search from <c>-e</c>, <c>-f</c> and the positional pattern.</summary>
internal static class SearchPatterns
{
    /// <summary>The patterns in order. Those of <c>-e</c> and <c>-f</c> are kept once each, as ripgrep does.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="input">Standard input, for <c>-f -</c>.</param>
    /// <param name="environment">The machine.</param>
    /// <exception cref="RipgrepStoppedException">A pattern file cannot be read.</exception>
    public static IReadOnlyList<string> Read(RipgrepSettings settings, StandardInput input, RipgrepEnvironment environment)
    {
        if (settings.PatternSources.Count == 0)
        {
            return [settings.Pattern!];
        }

        HashSet<string> seen = [];
        return [.. settings.PatternSources.SelectMany(source => ReadSource(source, input, environment)).Where(seen.Add)];
    }

    private static IReadOnlyList<string> ReadSource(RipgrepPatternSource source, StandardInput input, RipgrepEnvironment environment)
    {
        if (source.Kind == RipgrepPatternSourceKind.Regexp)
        {
            return [source.Value];
        }

        return PatternFile.ReadPatterns(source.Value == "-" ? ReadStandardInput(input) : InputFile.ReadText(source.Value, environment));
    }

    private static string ReadStandardInput(StandardInput input) => input.IsConsumed
        ? throw RipgrepStoppedException.FromRipgrep("error reading -f/--file from stdin: stdin has already been consumed")
        : input.ReadText();
}
