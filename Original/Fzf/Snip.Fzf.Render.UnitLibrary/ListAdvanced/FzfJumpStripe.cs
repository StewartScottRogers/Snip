using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// The label and the stripe of a line while fzf 0.76.0 waits for a jump (<c>printItem</c> in <c>src/terminal.go</c>, MIT):
/// labelled lines take turns with the <c>alt-bg</c> background, or with the current line's when <c>alt-bg</c> is unset.
/// </summary>
internal static class FzfJumpStripe
{
    /// <summary>The label in the pointer column, padded to its width; empty for a line past the last label.</summary>
    public static string LabelOf(int index, FzfAdvancedListSettings settings) =>
        index < settings.JumpLabels.Length ? settings.JumpLabels[index] + new string(' ', Math.Max(0, settings.List.PointerWidth - 1)) : string.Empty;

    /// <summary>Whether the line at <paramref name="index"/> is striped: the odd ones with <c>alt-bg</c>, the even ones without.</summary>
    public static bool IsStriped(int index, FzfAdvancedListSettings settings, FzfStyles styles) =>
        index < settings.JumpLabels.Length && index % 2 == (styles.AltBackground.Color.IsDefined ? 1 : 0);

    /// <summary><paramref name="style"/> on the stripe's background.</summary>
    public static CellStyle On(CellStyle style, FzfStyles styles) => styles.AltBackground.Color.IsDefined
        ? FzfStyleMerge.WithBackground(style, styles.AltBackground)
        : style with { Background = styles.CurrentPointerBlank.Background };
}
