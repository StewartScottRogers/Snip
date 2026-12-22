namespace Snip.Gdu.Tui.Listing;

/// <summary>The bar that shows an item's part of the listed sizes.</summary>
internal static class UsageBar
{
    private const string PartBlocks = " ▏▎▍▌▋▊▉";

    /// <summary>The bar in block characters, to an eighth of a column (gdu's <c>getUsageGraph</c>): 12 columns.</summary>
    /// <param name="percentage">0 to 100.</param>
    public static string Blocks(int percentage)
    {
        int full = percentage / 10;
        string part = percentage < 100 ? PartBlocks[percentage % 10 * 8 / 10].ToString() : string.Empty;
        return $" {new string('█', full)}{part}".PadRight(11) + "▏";
    }

    /// <summary>The bar in ASCII, to a column (gdu's <c>getUsageGraphOld</c>): 14 columns.</summary>
    /// <param name="percentage">0 to 100.</param>
    public static string Hashes(int percentage) => $" [{new string('#', percentage / 10),-10}] ";
}
