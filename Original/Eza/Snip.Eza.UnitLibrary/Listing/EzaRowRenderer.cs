using Snip.Eza.Render;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Listing;

/// <summary>
/// Prints rows through <see cref="EntryListRenderer"/>, adding each row's prefix before its name cell. Measured on eza
/// 0.23.5: a tree's branches are painted <c>xx</c> and a FILE's parent <c>lp</c>, and the name follows with the shortest
/// switch from that style to the name's (<c>ESC[1;90m├── ESC[33mmain.rs ESC[0m</c>, <c>ESC[1;90m└── ESC[0mtool.exe</c>).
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
        NamePair[] names = [.. rows.Select(NameCells)];
        return settings.Layout == EntryLayout.Long
            ? RenderLong(rows, names)
            : GridOutput.Render([.. names.Select(name => name.Shown)], settings.Layout == EntryLayout.OneLine, settings.Direction, settings.Width);
    }

    private string RenderLong(IReadOnlyList<EzaRow> rows, NamePair[] names)
    {
        string text = renderer.Render([.. rows.Select(row => row.Entry)]);
        return settings.LongGrid || names.All(name => name.Plain == name.Shown) ? text : WithPrefixes(text, names);
    }

    // The long view ends each row with the name cell, so the prefixed cell replaces it at the end of its line.
    private string WithPrefixes(string text, NamePair[] names)
    {
        string[] lines = text.Split('\n');
        int first = settings.Header ? 1 : 0;
        for (int index = 0; index < names.Length; index++)
        {
            string line = lines[first + index];
            lines[first + index] = line[..^names[index].Plain.Text.Length] + names[index].Shown.Text;
        }

        return string.Join('\n', lines);
    }

    private NamePair NameCells(EzaRow row)
    {
        EntryName name = row.Entry.Name;
        AnsiStyle style = settings.Colours?.FileNameStyle(name.Kind, name.IsExecutable, name.FileName) ?? AnsiStyle.Plain;
        GridCell cell = NameCell.Render(name, settings.Names, style);
        return new NamePair(cell, row.Prefix.Length == 0 ? cell : Prefixed(row, cell, style));
    }

    private GridCell Prefixed(EzaRow row, GridCell cell, AnsiStyle nameStyle)
    {
        AnsiStyle prefixStyle = row.PrefixStyle(settings.Colours?.Theme);
        AnsiStyle firstStyle = settings.Names.ShowIcons || settings.Names.Hyperlink ? AnsiStyle.Plain : nameStyle;
        string text = AnsiStyle.Infix(AnsiStyle.Plain, prefixStyle) + row.Prefix + AnsiStyle.Infix(prefixStyle, firstStyle)
            + cell.Text[AnsiStyle.Infix(AnsiStyle.Plain, firstStyle).Length..];
        return new GridCell(text, cell.DisplayWidth + NameWidth.Of(row.Prefix));
    }

    private readonly record struct NamePair(GridCell Plain, GridCell Shown);
}
