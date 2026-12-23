using Snip.Eza.Render;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Listing;

/// <summary>
/// Prints rows through <see cref="EntryListRenderer"/>, adding each row's suffix after its name cell and its lines below it.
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
            return renderer.RenderLong([.. rows.Select(row => new LongEntry(row.Entry, NameOf(row)) { LinesBelow = row.LinesBelow })]);
        }

        GridCell[] cells = [.. rows.SelectMany(row => row.LinesBelow.Prepend(NameOf(row)))];
        return GridOutput.Render(cells, settings.Layout == EntryLayout.OneLine, settings.Direction, settings.Width);
    }

    private GridCell NameOf(EzaRow row)
    {
        GridCell cell = renderer.NameOf(row.Entry);
        return new GridCell(cell.Text + row.Suffix, cell.DisplayWidth + NameWidth.Of(row.Suffix));
    }
}
