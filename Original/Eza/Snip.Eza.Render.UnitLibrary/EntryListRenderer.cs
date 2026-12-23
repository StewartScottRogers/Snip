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

        return RenderLong([.. entries.Select(entry => new LongEntry(entry, NameOf(entry)))]);
    }

    /// <summary>Renders entries in the long or grid-details view, with the name cells and the lines below them as given.</summary>
    /// <param name="entries">The entries of one listing.</param>
    /// <returns>The listing's text, each line ending in a line feed; empty for no entries.</returns>
    public string RenderLong(IReadOnlyList<LongEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        LongCells cells = new(settings, timestamps, [.. entries.Select(entry => entry.Entry)]);
        LongRow[] rows = [.. entries.Select(entry => new LongRow(cells.Row(entry.Entry), entry.Name) { LinesBelow = entry.LinesBelow })];
        LongListing listing = new(settings.Columns, rows, settings.Header, UnderlineHeader: settings.Colours is not null, settings.Windows)
        {
            HeaderStyle = settings.Colours?.Theme["hd"],
        };
        return LongOutput.Render(listing, settings.LongGrid, settings.Width);
    }

    /// <summary>Draws an entry's name cell.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The cell.</returns>
    public GridCell NameOf(ListedEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return NameCell.Render(entry.Name, NameSettingsFor(entry), NameStyle(entry), HashStyle);
    }

    /// <summary>Returns the style an entry's name cell starts in, for a caller that prints something painted before it.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The style; plain when the cell starts with an icon or a hyperlink.</returns>
    public AnsiStyle LeadingStyleOf(ListedEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return NameCell.LeadingStyle(entry.Name, NameSettingsFor(entry), NameStyle(entry), HashStyle);
    }

    private AnsiStyle? HashStyle => settings.Colours?.Theme["xx"];

    // Measured under -X: on Windows a broken link keeps its hyperlink and its --absolute=follow path, both to the link itself.
    private NameSettings NameSettingsFor(ListedEntry entry) => entry.Metadata.IsBrokenLink && !settings.Windows ? settings.Names.ForBrokenLink() : settings.Names;

    // Measured: a link shown by its target (-X) that has none is painted "or", and a directory mounted on "mp".
    private AnsiStyle NameStyle(ListedEntry entry)
    {
        if (settings.Colours is not { } colours)
        {
            return AnsiStyle.Plain;
        }

        EntryName name = entry.Name;
        if (entry.Metadata.IsBrokenLink)
        {
            return colours.Theme["or"];
        }

        return name.IsMountPoint ? colours.Theme["mp"] : colours.FileNameStyle(name.Kind, name.IsExecutable, name.FileName);
    }
}
