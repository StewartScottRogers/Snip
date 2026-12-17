using System.Text;

namespace Snip.Eza.Render.Long;

/// <summary>
/// eza 0.23.5's long view (<c>-l</c>), as measured: one line per entry, the columns padded to
/// their widest cell (header included) and one space apart, then the name, which is not padded.
/// <c>-h</c> adds a header line first. An empty listing prints nothing, header included.
/// </summary>
public static class LongLayout
{
    /// <summary>Renders the listing as a long table.</summary>
    /// <param name="listing">The columns, entries and header settings.</param>
    /// <returns>The table's text, each line ended by a line feed.</returns>
    public static string Render(LongListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);
        if (listing.Rows.Count == 0)
        {
            return string.Empty;
        }

        LongTable table = new(listing);
        StringBuilder text = new();
        foreach (LongRow row in table.HeaderRow is null ? listing.Rows : listing.Rows.Prepend(table.HeaderRow))
        {
            text.Append(table.PaddedCells(row).Text).Append(row.Name.Text).Append('\n');
        }

        return text.ToString();
    }
}
