using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Preview;

/// <summary>Works out where a preview starts from its layout's <c>+SCROLL[OFFSETS][/DENOM]</c>, as fzf's <c>evaluateScrollOffset</c>.</summary>
internal static class FzfPreviewScrollStart
{
    private static readonly Regex OtherCharacters = new("[^0-9/+-]", RegexOptions.CultureInvariant);

    private static readonly Regex Components = new("[+-][0-9]+|-?/[1-9][0-9]*", RegexOptions.CultureInvariant);

    /// <summary>The offset for the current item: its field's number and the fixed offsets, less one, less the height over the denominator.</summary>
    /// <param name="layout">The layout in effect.</param>
    /// <param name="height">The window's text lines.</param>
    /// <param name="expander">Replaces the <c>{FIELD}</c> or <c>{n}</c> placeholder.</param>
    /// <param name="state">The finder's state, read for the current item.</param>
    /// <returns>The offset, never negative; 0 without a scroll expression.</returns>
    internal static int Evaluate(FzfPreviewWindowSpec layout, int height, FzfPlaceholderExpander expander, IFzfPlaceholderState state)
    {
        if (layout.Scroll is null)
        {
            return 0;
        }

        using FzfExpandedCommand expanded = expander.Expand(layout.Scroll.Expression, false, state);
        string expression = OtherCharacters.Replace(expanded.Command, string.Empty);
        long offset = -1;
        foreach (string component in Components.Matches(expression).Select(match => match.Value))
        {
            int slash = component.IndexOf('/', StringComparison.Ordinal);
            if (slash >= 0)
            {
                offset -= FractionOf(Math.Max(0, height - layout.HeaderLines), component[(slash + 1)..]);
                break;
            }

            offset += GoIntegerOrZero(component);
        }

        return (int)Math.Clamp(offset, 0, int.MaxValue);
    }

    private static long FractionOf(long bodyHeight, string denominator)
    {
        long divisor = GoIntegerOrZero(denominator);
        return divisor == 0 ? 0 : bodyHeight / divisor;
    }

    /// <summary>Reads an integer as Go's <c>strconv.Atoi</c>, one too large for it being 0.</summary>
    private static long GoIntegerOrZero(string value) =>
        long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number) ? number : 0;
}
