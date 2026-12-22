using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>fzf 0.76.0's <c>gutter</c> (<c>src/terminal.go</c>, MIT): the pointer column of a line without a pointer, which raw mode draws with its own character.</summary>
internal static class FzfGutter
{
    /// <summary>Writes the gutter.</summary>
    /// <param name="writer">The line's writer.</param>
    /// <param name="settings">The list options.</param>
    /// <param name="styles">The theme's styles.</param>
    /// <param name="isCurrent">Whether the cursor is on the line.</param>
    /// <param name="isAlternate">Whether the line's result is every other one.</param>
    public static void Write(FzfRowWriter writer, FzfAdvancedListSettings settings, FzfStyles styles, bool isCurrent, bool isAlternate)
    {
        string text = settings.Raw ? (settings.List with { Gutter = settings.RawGutter }).PointerBlank : settings.List.PointerBlank;
        writer.Write(text, isCurrent ? styles.CurrentPointerBlank : StyleOf(settings, styles, isAlternate));
    }

    private static CellStyle StyleOf(FzfAdvancedListSettings settings, FzfStyles styles, bool isAlternate)
    {
        if (settings.List.IsGutterReversed && !settings.Raw)
        {
            return isAlternate ? styles.AltPointerBlank : styles.PointerBlank;
        }

        return isAlternate ? styles.AltGutter : styles.Gutter;
    }
}
