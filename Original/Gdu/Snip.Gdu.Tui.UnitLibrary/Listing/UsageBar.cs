namespace Snip.Gdu.Tui.Listing;

/// <summary>The bar that shows an item's part of the listed sizes.</summary>
internal static class UsageBar
{
    private const string PartBlocks = " ▏▎▍▌▋▊▉";

    // gdu draws as many as the percentage says; no terminal shows more than this.
    private const int MostBlocks = 10_000;

    /// <summary>The bar in block characters, to an eighth of a column (gdu's <c>getUsageGraph</c>): 12 columns.</summary>
    /// <param name="percentage">More than 100 where an ignored item is left out of the whole. Below 0, where the whole is, it is empty and wider.</param>
    public static string Blocks(int percentage)
    {
        int full = Math.Clamp(percentage / 10, -MostBlocks, MostBlocks);
        int eighths = percentage % 10 * 8 / 10;
        string part = percentage < 100 && eighths >= 0 ? PartBlocks[eighths].ToString() : string.Empty;
        return $" {new string('█', Math.Max(0, full))}{part}{new string(' ', Math.Max(0, 9 - full))}▏";
    }

    /// <summary>The bar in ASCII, to a column (gdu's <c>getUsageGraphOld</c>): 14 columns.</summary>
    public static string Hashes(int percentage) => $" [{new string('#', Math.Clamp(percentage / 10, 0, 10)),-10}] ";
}
