using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;

namespace Snip.Eza.Code.Rendering;

/// <summary>Paints one <c>--loc</c> cell.</summary>
internal static class CodeCell
{
    /// <summary>Paints a text, or the <c>-</c> eza prints for none, which is <c>xx</c>.</summary>
    /// <param name="text">The text, ASCII, or <see langword="null"/>.</param>
    /// <param name="key">The text's theme key.</param>
    /// <param name="theme">The theme, or <see langword="null"/> when colour is off.</param>
    /// <returns>The cell.</returns>
    public static GridCell Paint(string? text, string key, EzaTheme? theme)
    {
        string shown = text ?? "-";
        AnsiStyle style = theme?[text is null ? "xx" : key] ?? AnsiStyle.Plain;
        return new GridCell(style.Paint(shown), shown.Length);
    }
}
