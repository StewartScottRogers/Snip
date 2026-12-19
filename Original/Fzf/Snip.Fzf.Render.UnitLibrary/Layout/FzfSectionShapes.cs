using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// Each section's border style as fzf 0.76.0's finder draws it: <c>postProcessOptions</c> gives an undefined
/// style its default and <c>NewTerminal</c> turns <c>line</c> into the side facing the list. The header lines'
/// style stays <see cref="FzfBorderStyle.Undefined"/> when no option set it; <see cref="FzfBorderStyle.None"/>
/// there is fzf's phantom border, a section of its own without sides.
/// </summary>
/// <param name="Border">The border around the finder.</param>
/// <param name="List">The list's border.</param>
/// <param name="Input">The input's border.</param>
/// <param name="Header">The header's border.</param>
/// <param name="HeaderLines">The header lines' border.</param>
/// <param name="Footer">The footer's border.</param>
internal sealed record FzfSectionShapes(
    FzfBorderStyle Border,
    FzfBorderStyle List,
    FzfBorderStyle Input,
    FzfBorderStyle Header,
    FzfBorderStyle HeaderLines,
    FzfBorderStyle Footer)
{
    /// <summary>The styles the finder draws for <paramref name="settings"/>.</summary>
    public static FzfSectionShapes Resolve(FzfLayoutSettings settings)
    {
        FzfBorderStyles styles = settings.Borders;
        FzfLayout layout = settings.Layout;
        FzfBorderStyle list = Defined(styles.List, FzfBorderStyle.None);
        bool inlineSupported = list.HasTop() && list.HasBottom();
        FzfBorderStyle awayFromListInReverse = Side(layout == FzfLayout.Reverse, FzfBorderStyle.Bottom, FzfBorderStyle.Top);
        return new FzfSectionShapes(
            ResolveLine(Defined(styles.Border, FzfBorderStyle.None), Side(settings.IsFullscreen, FzfBorderStyle.None, FzfBorderStyle.Top)),
            list,
            ResolveLine(Defined(styles.Input, FzfBorderStyle.None), awayFromListInReverse),
            ResolveLine(InlineOrLine(Defined(styles.Header, FzfBorderStyle.None), inlineSupported), awayFromListInReverse),
            ResolveLine(InlineOrLine(styles.HeaderLines, inlineSupported), Side(layout == FzfLayout.Default, FzfBorderStyle.Top, FzfBorderStyle.Bottom)),
            ResolveLine(InlineOrLine(Defined(styles.Footer, FzfBorderStyle.Line), inlineSupported), Side(layout == FzfLayout.Reverse, FzfBorderStyle.Top, FzfBorderStyle.Bottom)));
    }

    private static FzfBorderStyle Side(bool condition, FzfBorderStyle whenTrue, FzfBorderStyle otherwise) => condition ? whenTrue : otherwise;

    private static FzfBorderStyle Defined(FzfBorderStyle style, FzfBorderStyle fallback) => style == FzfBorderStyle.Undefined ? fallback : style;

    /// <summary>An inline border needs a list border with a top and a bottom to sit between; without one it is a line.</summary>
    private static FzfBorderStyle InlineOrLine(FzfBorderStyle style, bool inlineSupported) =>
        style == FzfBorderStyle.Inline && !inlineSupported ? FzfBorderStyle.Line : style;

    private static FzfBorderStyle ResolveLine(FzfBorderStyle style, FzfBorderStyle side) => style == FzfBorderStyle.Line ? side : style;
}
