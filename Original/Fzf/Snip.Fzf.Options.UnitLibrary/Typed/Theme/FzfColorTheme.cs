using System.Collections.Immutable;
using E = Snip.Fzf.Options.Typed.Theme.FzfThemeElement;

namespace Snip.Fzf.Options.Typed.Theme;

/// <summary>
/// A colour theme of fzf 0.76.0 (<c>tui.ColorTheme</c>) as the options leave it, before the finder
/// resolves the elements left <see cref="FzfColorAttribute.Undefined"/> from the ones they inherit from.
/// </summary>
public sealed class FzfColorTheme
{
    private readonly ImmutableDictionary<FzfThemeElement, FzfColorAttribute> elements;

    private FzfColorTheme(bool colored, ImmutableDictionary<FzfThemeElement, FzfColorAttribute> elements)
    {
        Colored = colored;
        this.elements = elements;
    }

    /// <summary>fzf's <c>NoColorTheme</c> (<c>--color=bw</c>, <c>--no-color</c>, <c>NO_COLOR</c>): the root elements in the terminal's default colour.</summary>
    public static FzfColorTheme NoColor { get; } = Create(
        false,
        (E.Input, FzfColorAttribute.DefaultColor), (E.Fg, FzfColorAttribute.DefaultColor), (E.Bg, FzfColorAttribute.DefaultColor),
        (E.CurrentBg, FzfColorAttribute.DefaultColor), (E.Prompt, FzfColorAttribute.DefaultColor), (E.Highlight, FzfColorAttribute.DefaultColor),
        (E.Spinner, FzfColorAttribute.DefaultColor), (E.Info, FzfColorAttribute.DefaultColor), (E.Pointer, FzfColorAttribute.DefaultColor),
        (E.Marker, FzfColorAttribute.DefaultColor), (E.Header, FzfColorAttribute.DefaultColor), (E.Footer, FzfColorAttribute.DefaultColor),
        (E.Label, FzfColorAttribute.DefaultColor));

    /// <summary>fzf's <c>EmptyTheme</c>, the theme before any <c>--color</c>: coloured, with every element unset.</summary>
    public static FzfColorTheme Empty { get; } = Create(true);

    /// <summary>fzf's <c>Default16</c> (<c>--color=16</c>, <c>--color=base16</c>, <c>+2</c>), the default on a 16-colour terminal.</summary>
    public static FzfColorTheme Default16 { get; } = CreateColored(
        Ansi(E.CurrentBg, 8), Ansi(E.Prompt, 4), Ansi(E.Highlight, 2), Ansi(E.CurrentFg, 15), Ansi(E.CurrentHighlight, 10),
        Ansi(E.Spinner, 2), Ansi(E.Info, 3), Ansi(E.Pointer, 1), Ansi(E.Marker, 5), Ansi(E.Header, 6), Ansi(E.Footer, 6),
        (E.Label, FzfColorAttribute.DefaultColor));

    /// <summary>fzf's <c>Dark256</c> (<c>--color=dark</c>), the default on a 256-colour terminal.</summary>
    public static FzfColorTheme Dark256 { get; } = CreateColored(
        Ansi(E.CurrentBg, 236), Ansi(E.Prompt, 110), Ansi(E.Highlight, 108), Ansi(E.CurrentFg, 254), Ansi(E.CurrentHighlight, 151),
        Ansi(E.Spinner, 148), Ansi(E.Info, 144), Ansi(E.Pointer, 161), Ansi(E.Marker, 168), Ansi(E.Header, 109), Ansi(E.Footer, 109),
        Ansi(E.Border, 59), Ansi(E.Label, 145));

    /// <summary>fzf's <c>Light256</c> (<c>--color=light</c>).</summary>
    public static FzfColorTheme Light256 { get; } = CreateColored(
        Ansi(E.CurrentBg, 251), Ansi(E.Prompt, 25), Ansi(E.Highlight, 66), Ansi(E.CurrentFg, 237), Ansi(E.CurrentHighlight, 23),
        Ansi(E.Spinner, 65), Ansi(E.Info, 101), Ansi(E.Pointer, 161), Ansi(E.Marker, 168), Ansi(E.Header, 31), Ansi(E.Footer, 31),
        Ansi(E.Border, 145), Ansi(E.Label, 59));

    /// <summary>Whether the theme is coloured; fzf marks only <see cref="NoColor"/> as not, and then underlines matches and reverses the current line.</summary>
    public bool Colored { get; }

    /// <summary>The colour and attributes of <paramref name="element"/>.</summary>
    /// <param name="element">The theme element.</param>
    public FzfColorAttribute this[FzfThemeElement element] => elements.GetValueOrDefault(element, FzfColorAttribute.Undefined);

    /// <summary>
    /// The theme a terminal with <paramref name="colors"/> colours starts from when no <c>--color</c> names a base
    /// scheme: <see cref="Dark256"/> from 256 colours up, <see cref="Default16"/> below (the renderer's <c>DefaultTheme</c>).
    /// </summary>
    /// <param name="colors">How many colours the terminal shows.</param>
    /// <returns>The renderer's default theme.</returns>
    public static FzfColorTheme ForColorDepth(int colors) => colors >= 256 ? Dark256 : Default16;

    /// <summary>This theme with <paramref name="element"/> set to <paramref name="value"/>.</summary>
    /// <param name="element">The theme element.</param>
    /// <param name="value">Its new colour and attributes.</param>
    /// <returns>The changed theme.</returns>
    public FzfColorTheme With(FzfThemeElement element, FzfColorAttribute value) => new(Colored, elements.SetItem(element, value));

    private static (FzfThemeElement, FzfColorAttribute) Ansi(FzfThemeElement element, int index) => (element, FzfColorAttribute.Ansi(index));

    private static FzfColorTheme CreateColored(params (FzfThemeElement Element, FzfColorAttribute Value)[] colors) =>
        Create(true, [(E.Input, FzfColorAttribute.DefaultColor), (E.Fg, FzfColorAttribute.DefaultColor), (E.Bg, FzfColorAttribute.DefaultColor), .. colors]);

    private static FzfColorTheme Create(bool colored, params (FzfThemeElement Element, FzfColorAttribute Value)[] colors) =>
        new(colored, colors.ToImmutableDictionary(color => color.Element, color => color.Value));
}
