using System.Text;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.Long;

/// <summary>
/// The column widths of one long view, measured over every entry and the header, and each entry's
/// cells padded to them: left-aligned or right-aligned as the column is, each followed by one space.
/// </summary>
internal sealed class LongTable
{
    private static readonly AnsiStyle DefaultHeaderStyle = new(AnsiAttributes.Underline);

    private readonly LongListing listing;
    private readonly int[] widths;

    /// <summary>Measures the listing's columns.</summary>
    /// <param name="listing">The listing.</param>
    internal LongTable(LongListing listing)
    {
        this.listing = listing;
        HeaderRow = listing.Header ? BuildHeaderRow(listing) : null;
        widths = new int[listing.Columns.Count];
        foreach (LongRow row in HeaderRow is null ? listing.Rows : listing.Rows.Prepend(HeaderRow))
        {
            for (int column = 0; column < widths.Length; column++)
            {
                widths[column] = Math.Max(widths[column], row.Cells[column].DisplayWidth);
            }
        }
    }

    /// <summary>The header line's cells and <c>Name</c>, or <see langword="null"/> without <c>-h</c>.</summary>
    internal LongRow? HeaderRow { get; }

    /// <summary>The row's cells, each padded to its column and followed by one space.</summary>
    /// <param name="row">An entry or the header row.</param>
    /// <returns>The text and its display width; empty when there are no columns.</returns>
    internal GridCell PaddedCells(LongRow row)
    {
        StringBuilder text = new();
        int displayWidth = 0;
        for (int column = 0; column < widths.Length; column++)
        {
            GridCell cell = row.Cells[column];
            int padding = widths[column] - cell.DisplayWidth;
            bool right = LongColumnHeaders.IsRightAligned(listing.Columns[column]);
            text.Append(' ', right ? padding : 0).Append(cell.Text).Append(' ', right ? 0 : padding).Append(' ');
            displayWidth += widths[column] + 1;
        }

        return new GridCell(text.ToString(), displayWidth);
    }

    private static LongRow BuildHeaderRow(LongListing listing) =>
        new(
            [.. listing.Columns.Select(column => HeaderCell(LongColumnHeaders.Header(column, listing.Windows), HeaderStyle(listing)))],
            HeaderCell(LongColumnHeaders.NameHeader, HeaderStyle(listing)));

    private static AnsiStyle HeaderStyle(LongListing listing) =>
        listing.UnderlineHeader ? listing.HeaderStyle ?? DefaultHeaderStyle : AnsiStyle.Plain;

    private static GridCell HeaderCell(string header, AnsiStyle style) => new(style.Paint(header), header.Length);
}
