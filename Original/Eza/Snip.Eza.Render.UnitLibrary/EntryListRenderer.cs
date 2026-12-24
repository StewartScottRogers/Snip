using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Names.Links;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Render;

/// <summary>
/// Prints a list of entries in eza 0.23.5's one-line, grid, long or grid-details view, composing the name cells
/// (<see cref="NameCell"/>, and <see cref="LinkNameCell"/> for a link shown with its target), the colours
/// (<see cref="RenderSettings.Colours"/>) and the layouts (<see cref="GridOutput"/>, <see cref="LongOutput"/>).
/// </summary>
/// <remarks>
/// Measured: a link is shown with its target in every view but the two that fit a known width, the grid and grid-details;
/// there a broken link's own name is painted <c>or</c>.
/// </remarks>
/// <param name="settings">The options, as plain values.</param>
/// <param name="timeProvider">The clock and time zone the date columns are formatted against.</param>
public sealed class EntryListRenderer(RenderSettings settings, TimeProvider timeProvider)
{
    private readonly RenderSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));
    private readonly TimestampFormatter timestamps = new(timeProvider ?? throw new ArgumentNullException(nameof(timeProvider)));
    private readonly LinkStyles linkStyles = settings.Colours is { } colours ? LinkStyles.FromTheme(colours.Theme) : LinkStyles.Plain;

    private LinkPathFlavour LinkPaths => settings.Windows ? LinkPathFlavour.Windows : LinkPathFlavour.Unix;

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

    /// <summary>
    /// Renders entries in the long view, with the name cells and the lines below them as given, or in the grid-details view,
    /// which has neither the lines nor the links' targets.
    /// </summary>
    /// <param name="entries">The entries of one listing.</param>
    /// <returns>The listing's text, each line ending in a line feed; empty for no entries.</returns>
    public string RenderLong(IReadOnlyList<LongEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        LongCells cells = new(settings, timestamps, [.. entries.Select(entry => entry.Entry)]);
        LongRow[] rows = [.. entries.Select(entry => new LongRow(cells.Row(entry.Entry), entry.Name) { LinesBelow = entry.LinesBelow })];
        LongListing table = new(settings.Columns, rows, settings.Header, UnderlineHeader: settings.Colours is not null, settings.Windows)
        {
            HeaderStyle = settings.Colours?.Theme["hd"],
        };
        LongListing? grid = settings.LongGrid
            ? table with { Rows = [.. entries.Zip(rows, (entry, row) => new LongRow(row.Cells, NameWithoutTarget(entry.Entry)))] }
            : null;
        return LongOutput.Render(table, grid, settings.Width, settings.MinimumGridRows);
    }

    /// <summary>Draws an entry's name cell: in the grid without a link's target, in the long table and the one-line view with it.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The cell.</returns>
    public GridCell NameOf(ListedEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        bool inGrid = settings.Layout == EntryLayout.Grid && settings.Width is not null;
        return entry.Name.LinkTarget is { } target && !inGrid
            ? LinkNameCell.Render(entry.Name, target, settings.Names, OwnStyle(entry.Name), TargetStyle(target), linkStyles, LinkPaths)
            : NameWithoutTarget(entry);
    }

    private GridCell NameWithoutTarget(ListedEntry entry)
    {
        bool isBroken = entry.Metadata.IsBrokenLink || entry.Name.LinkTarget is { IsBroken: true };
        return NameCell.Render(entry.Name, settings.Names, isBroken ? linkStyles.BrokenArrow : OwnStyle(entry.Name), linkStyles.Arrow, linkStyles.TargetDirectory, linkStyles.Escape);
    }

    private AnsiStyle OwnStyle(EntryName name) => FileStyle(name.Kind, name.IsExecutable, name.IsMountPoint, name.FileName);

    private AnsiStyle TargetStyle(LinkTarget target) => target.IsBroken
        ? AnsiStyle.Plain
        : FileStyle(target.Kind, target.IsExecutable, target.IsMountPoint, LinkTargetPath.Split(LinkTargetPath.WithoutVerbatimPrefix(target.Path, LinkPaths), LinkPaths).Name);

    // Measured: a directory mounted on is painted "mp".
    private AnsiStyle FileStyle(EntryKind kind, bool isExecutable, bool isMountPoint, string fileName)
    {
        if (settings.Colours is not { } colours)
        {
            return AnsiStyle.Plain;
        }

        return isMountPoint ? colours.Theme["mp"] : colours.FileNameStyle(kind, isExecutable, fileName);
    }
}
