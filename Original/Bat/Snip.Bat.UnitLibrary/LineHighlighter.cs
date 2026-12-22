using System.Text;
using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Highlighting;
using Snip.Bat.Themes.Engine;

namespace Snip.Bat;

/// <summary>Highlights one input's lines in order, as syntect's <c>HighlightLines</c> does for bat: each line parsed by
/// the syntax, cut wherever its scopes change, and each run given the theme's style for its scopes.</summary>
/// <param name="syntaxes">The linked syntaxes.</param>
/// <param name="syntax">The input's syntax; one of <paramref name="syntaxes"/>.</param>
/// <param name="theme">The theme.</param>
internal sealed class LineHighlighter(LinkedSyntaxSet syntaxes, SyntaxDefinition syntax, Theme theme)
{
    // bat does not highlight a line of more UTF-8 bytes than this: it parses an empty line instead.
    private const int LongestHighlightedLine = 16 * 1024;

    private readonly SyntaxLineParser parser = new(syntaxes, syntax);
    private readonly ScopeStack scopes = new();
    private readonly ThemeHighlighter themeHighlighter = new(theme);
    private readonly Dictionary<string, ThemeStyle> stylesByScopes = new(StringComparer.Ordinal);

    /// <summary>Highlights the next line; every line of the input must be given, printed or not.</summary>
    /// <param name="line">The line, with its terminator.</param>
    /// <returns>The line's runs of text, in order.</returns>
    /// <exception cref="BatErrorException">The syntax refers to a context that does not exist.</exception>
    public IReadOnlyList<StyledRegion> Highlight(string line)
    {
        if (Encoding.UTF8.GetByteCount(line) > LongestHighlightedLine)
        {
            return [HighlightShortLine("\n")[0] with { Text = line }];
        }

        return HighlightShortLine(line);
    }

    private List<StyledRegion> HighlightShortLine(string line)
    {
        try
        {
            List<StyledRegion> regions = [.. ScopedTextSplitter.Split(line, parser.ParseLine(line), scopes).Select(run => new StyledRegion(run.Text, StyleFor(run.Scopes)))];
            KeepSurrogatePairsWhole(regions);
            return regions;
        }
        catch (SyntaxHighlightingException unresolved)
        {
            throw new BatErrorException(unresolved.Message);
        }
    }

    // A .NET pattern can end a match inside a character past U+FFFF; the character then belongs to the first run.
    private static void KeepSurrogatePairsWhole(List<StyledRegion> regions)
    {
        for (int index = regions.Count - 1; index > 0; index--)
        {
            StyledRegion before = regions[index - 1];
            StyledRegion region = regions[index];
            if (char.IsHighSurrogate(before.Text[^1]) && char.IsLowSurrogate(region.Text[0]))
            {
                regions[index - 1] = before with { Text = before.Text + region.Text[0] };
                regions[index] = region with { Text = region.Text[1..] };
            }
        }

        regions.RemoveAll(region => region.Text.Length == 0);
    }

    private ThemeStyle StyleFor(IReadOnlyList<string> stack)
    {
        string key = string.Join(' ', stack);
        if (!stylesByScopes.TryGetValue(key, out ThemeStyle style))
        {
            style = themeHighlighter.StyleFor([.. stack.Select(Scope.Parse)]);
            stylesByScopes.Add(key, style);
        }

        return style;
    }
}
