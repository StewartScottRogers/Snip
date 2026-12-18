using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Theme;

/// <summary>Turns resolved theme values into the terminal model's colours, attributes and cell styles.</summary>
internal static class ThemeStyleConversion
{
    private static readonly (int Bits, CellAttributes Attribute)[] AttributeBits =
    [
        ((int)FzfTextAttributes.Bold | ThemeColour.BoldForce, CellAttributes.Bold),
        ((int)FzfTextAttributes.Dim, CellAttributes.Dim),
        ((int)FzfTextAttributes.Italic, CellAttributes.Italic),
        ((int)FzfTextAttributes.Underline, CellAttributes.Underline),
        ((int)FzfTextAttributes.Blink, CellAttributes.Blink),
        ((int)FzfTextAttributes.Reverse, CellAttributes.Reverse),
        ((int)FzfTextAttributes.StrikeThrough, CellAttributes.Strikethrough),
    ];

    /// <summary>
    /// fzf's <c>initPalette</c> <c>pair(fg, bg)</c>: the foreground's colour and attributes over the background's colour;
    /// a default-coloured, reversed foreground drops the background, so the reversed text shows the terminal's colours.
    /// </summary>
    /// <param name="foreground">The element that gives the text colour and attributes.</param>
    /// <param name="background">The element that gives the background colour.</param>
    /// <returns>The cell style.</returns>
    public static CellStyle Pair(ThemeColour foreground, ThemeColour background)
    {
        bool reversedDefault = foreground.Color.Kind == FzfColorKind.Default && (foreground.Attributes & ThemeColour.Reverse) != 0;
        TerminalColour backgroundColour = reversedDefault ? TerminalColour.Default : ToTerminalColour(background.Color);
        return new CellStyle(ToTerminalColour(foreground.Color), backgroundColour, ToCellAttributes(foreground.Attributes));
    }

    /// <summary>
    /// The colour a terminal is sent for <paramref name="color"/>, as fzf's light renderer writes it: an unset colour is
    /// the terminal's default, and an RGB colour stays RGB whatever the terminal's depth (measured: fzf 0.76.0 sends
    /// <c>38;2;R;G;B</c> under <c>TERM=xterm</c> too).
    /// </summary>
    /// <param name="color">The theme colour.</param>
    /// <returns>The terminal colour.</returns>
    public static TerminalColour ToTerminalColour(FzfColor color) => color.Kind switch
    {
        FzfColorKind.Ansi => TerminalColour.FromAnsi((byte)color.Value),
        FzfColorKind.Rgb => TerminalColour.FromRgb((byte)(color.Value >> 16), (byte)(color.Value >> 8), (byte)color.Value),
        _ => TerminalColour.Default,
    };

    /// <summary>The attributes fzf's light renderer draws for <paramref name="bits"/> (<c>attrCodes</c>); <c>--bold</c>'s bold is bold.</summary>
    /// <param name="bits">fzf's attribute bits.</param>
    /// <returns>The cell attributes.</returns>
    public static CellAttributes ToCellAttributes(int bits) =>
        AttributeBits.Where(pair => (bits & pair.Bits) != 0).Aggregate(CellAttributes.None, (all, pair) => all | pair.Attribute);

    /// <summary>A resolved value as a theme colour attribute, with <c>--bold</c>'s bold given as <see cref="FzfTextAttributes.Bold"/>.</summary>
    /// <param name="value">The resolved value.</param>
    /// <returns>The colour attribute.</returns>
    public static FzfColorAttribute ToColorAttribute(ThemeColour value)
    {
        int bits = (value.Attributes & ThemeColour.BoldForce) != 0 ? (value.Attributes & ~ThemeColour.BoldForce) | (int)FzfTextAttributes.Bold : value.Attributes;
        return new FzfColorAttribute(value.Color, (FzfTextAttributes)bits);
    }
}
