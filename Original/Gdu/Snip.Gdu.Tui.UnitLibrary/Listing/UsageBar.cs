namespace Snip.Gdu.Tui.Listing;

/// <summary>The bar that shows an item's part of the listed sizes.</summary>
internal static class UsageBar
{
    private const string PartBlocks = " ▏▎▍▌▋▊▉";

    // gdu draws as many as the percentage says; no terminal shows more than this.
    private const int MostBlocks = 10_000;

    /// <summary>The bar in block characters, to an eighth of a column (gdu's <c>getUsageGraph</c>): 12 columns.</summary>
    /// <param name="percentage">From 0; more than 100 where an ignored item is left out of the whole.</param>
    public static string Blocks(int percentage)
    {
        int full = Math.Min(percentage / 10, MostBlocks);
        string part = percentage < 100 ? PartBlocks[percentage % 10 * 8 / 10].ToString() : string.Empty;
        return $" {new string('█', full)}{part}".PadRight(11) + "▏";
    }

    /// <summary>The bar in ASCII, to a column (gdu's <c>getUsageGraphOld</c>): 14 columns.</summary>
    /// <param name="percentage">From 0.</param>
    public static string Hashes(int percentage) => $" [{new string('#', Math.Min(percentage / 10, 10)),-10}] ";
}
