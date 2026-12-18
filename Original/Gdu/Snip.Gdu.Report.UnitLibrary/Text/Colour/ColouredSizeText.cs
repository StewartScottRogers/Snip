namespace Snip.Gdu.Report.Text.Colour;

/// <summary>Formats a size or an item count as gdu's terminal listing shows it (gdu's <c>formatSize</c> and <c>formatCount</c> with colour on): the number painted, the unit after it unpainted.</summary>
public static class ColouredSizeText
{
    /// <summary>Formats a size: a raw <c>--no-prefix</c> number or a <c>BLOCK_SIZE</c> count is painted whole, unit included; otherwise only the number before the unit (<c>5.9</c> of <c>5.9 KiB</c>).</summary>
    /// <param name="size">The size in bytes.</param>
    /// <param name="options">The listing's options.</param>
    /// <param name="colours">How the number is painted.</param>
    /// <returns>The size as gdu shows it on a terminal.</returns>
    public static string FormatSize(long size, TextListingOptions options, BoldColourText colours)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(colours);
        string plain = DiskSizeText.Format(size, options);
        if (options.NoPrefix || options.BlockSize > 0)
        {
            return colours.Orange(plain);
        }

        int unitStart = plain.IndexOf(' ', StringComparison.Ordinal);
        return colours.Orange(plain[..unitStart]) + plain[unitStart..];
    }

    /// <summary>Formats an item count: the number painted, a <c>k</c>, <c>M</c> or <c>G</c> after it unpainted (<c>1.2</c> of <c>1.2k</c>).</summary>
    /// <param name="count">The item count.</param>
    /// <param name="colours">How the number is painted.</param>
    /// <returns>The count as gdu shows it on a terminal.</returns>
    public static string FormatItemCount(long count, BoldColourText colours)
    {
        ArgumentNullException.ThrowIfNull(colours);
        string plain = ItemCountText.Format(count);
        int unitStart = char.IsAsciiLetter(plain[^1]) ? plain.Length - 1 : plain.Length;
        return colours.Red(plain[..unitStart]) + plain[unitStart..];
    }
}
