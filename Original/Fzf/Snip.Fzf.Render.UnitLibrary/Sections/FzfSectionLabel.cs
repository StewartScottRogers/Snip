using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>The label on a section's border.</summary>
/// <param name="Text">The label; an empty one draws nothing.</param>
/// <param name="Position">Where it sits on the border.</param>
public readonly record struct FzfSectionLabel(string Text, FzfLabelPosition Position)
{
    /// <summary>No label.</summary>
    public static FzfSectionLabel None { get; } = new(string.Empty, FzfLabelPosition.Center);

    /// <summary>The label as a border draws it: in <paramref name="style"/>, with the ellipsis, tab stop and colour switch of the list options.</summary>
    internal FzfBorderLabel On(CellStyle style, FzfListSettings settings) =>
        new(Text, Position, style, settings.Ellipsis) { Tabstop = settings.Tabstop, Colored = settings.Colored };
}
