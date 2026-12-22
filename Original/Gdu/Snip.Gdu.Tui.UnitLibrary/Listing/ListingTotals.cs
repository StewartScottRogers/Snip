namespace Snip.Gdu.Tui.Listing;

/// <summary>The sums over the rows not ignored that the footer shows.</summary>
/// <param name="DiskUsage">Their disk usage.</param>
/// <param name="ApparentSize">Their apparent size.</param>
/// <param name="ItemCount">Their items, each directory itself included.</param>
internal readonly record struct ListingTotals(long DiskUsage, long ApparentSize, long ItemCount);
