using Snip.Eza.Render;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Listing;

/// <summary>
/// Prints rows through <see cref="EntryListRenderer"/>, adding each row's prefix before its name cell, its suffix after it
/// and its lines below it. Measured on eza 0.23.5: a tree's branches are painted <c>xx</c> and a FILE's parent <c>lp</c>, and
/// the name follows with the shortest switch from that style to the name's
/// (<c>ESC[1;90m├── ESC[33mmain.rs ESC[0m</c>, <c>ESC[1;90m└── ESC[0mtool.exe</c>).
/// </summary>
/// <param name="settings">The render settings.</param>
/// <param name="time">The clock the date columns are formatted against.</param>
internal sealed class EzaRowRenderer(RenderSettings settings, TimeProvider time)
{
    private readonly EntryListRenderer renderer = new(settings, time);

    /// <summary>Renders the rows, in the order given.</summary>
    /// <param name="rows">The rows of one listing.</param>
    /// <returns>The listing's text, each line ending in a line feed; empty for no rows.</returns>
    public string Render(IReadOnlyList<EzaRow> rows)
    {
        if (settings.Layout == EntryLayout.Long)
        {
            return renderer.RenderLong([.. rows.Select(row => InGridDetails ? PlainEntry(row) : DetailedEntry(row))]);
        }

        GridCell[] cells = [.. rows.SelectMany(row => row.LinesBelow.Prepend(NameOf(row)))];
        return GridOutput.Render(cells, settings.Layout == EntryLayout.OneLine, settings.Direction, settings.Width);
    }

    // Measured: the grid-details view prints neither mounts nor attributes; without a known width -l -G is a long table.
    private bool InGridDetails => settings.LongGrid && settings.Width is not null;

    private LongEntry PlainEntry(EzaRow row) => new(row.Entry, renderer.NameOf(row.Entry));

    private LongEntry DetailedEntry(EzaRow row) => new(row.Entry, NameOf(row)) { LinesBelow = row.LinesBelow };

    private GridCell NameOf(EzaRow row)
    {
        GridCell cell = renderer.NameOf(row.Entry);
        GridCell prefixed = row.Prefix.Length == 0 ? cell : Prefixed(row, cell);
        return new GridCell(prefixed.Text + row.Suffix, prefixed.DisplayWidth + NameWidth.Of(row.Suffix));
    }

    private GridCell Prefixed(EzaRow row, GridCell cell)
    {
        AnsiStyle prefixStyle = row.PrefixStyle(settings.Colours?.Theme);
        AnsiStyle firstStyle = renderer.LeadingStyleOf(row.Entry);
        string text = AnsiStyle.Infix(AnsiStyle.Plain, prefixStyle) + row.Prefix + AnsiStyle.Infix(prefixStyle, firstStyle)
            + cell.Text[AnsiStyle.Infix(AnsiStyle.Plain, firstStyle).Length..];
        return new GridCell(text, cell.DisplayWidth + NameWidth.Of(row.Prefix));
    }
}
