using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Render;

/// <summary>
/// Prints a list of entries in eza 0.23.5's one-line, grid, long or grid-details view, composing the name cells
/// (<see cref="NameCell"/>), the colours (<see cref="RenderSettings.Colours"/>) and the layouts
/// (<see cref="GridOutput"/>, <see cref="LongOutput"/>).
/// </summary>
/// <param name="settings">The options, as plain values.</param>
/// <param name="timeProvider">The clock and time zone the date columns are formatted against.</param>
public sealed class EntryListRenderer(RenderSettings settings, TimeProvider timeProvider)
{
    private readonly RenderSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));
    private readonly TimestampFormatter timestamps = new(timeProvider ?? throw new ArgumentNullException(nameof(timeProvider)));

    /// <summary>Renders the entries, in the order given.</summary>
    /// <param name="entries">The entries of one listing.</param>
    /// <returns>The listing's text, each line ending in a line feed; empty for no entries.</returns>
    public string Render(IReadOnlyList<ListedEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (settings.Layout != EntryLayout.Long)
        {
            GridCell[] names = [.. entries.Select(NameOf)];
            return GridOutput.Render(names, settings.Layout == EntryLayout.OneLine, settings.Direction, settings.Width);
        }

        LongCells cells = new(settings, timestamps, entries);
        LongRow[] rows = [.. entries.Select(entry => new LongRow(cells.Row(entry), NameOf(entry)))];
        LongListing listing = new(settings.Columns, rows, settings.Header, UnderlineHeader: settings.Colours is not null, settings.Windows)
        {
            HeaderStyle = settings.Colours?.Theme["hd"],
        };
        return LongOutput.Render(listing, settings.LongGrid, settings.Width);
    }

    private GridCell NameOf(ListedEntry entry)
    {
        EntryName name = entry.Name;
        AnsiStyle style = settings.Colours?.FileNameStyle(name.Kind, name.IsExecutable, name.FileName) ?? AnsiStyle.Plain;
        return NameCell.Render(name, settings.Names, style);
    }
}
