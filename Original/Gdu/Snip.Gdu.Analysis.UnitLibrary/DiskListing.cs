namespace Snip.Gdu.Analysis;

/// <summary>What gdu's non-interactive mode prints for a scanned tree, in its order, before formatting.</summary>
/// <param name="Kind">Which report it is.</param>
/// <param name="Entries">Its lines, in the order gdu prints them, each made when it is asked for: a deep tree's paths together can be far larger than the tree.</param>
/// <param name="IsUnderVirtualTop">Whether the listed items are several scanned roots, which gdu labels with their absolute paths and never prefixes with <c>/</c>.</param>
public sealed record DiskListing(ListingKind Kind, IEnumerable<ListingEntry> Entries, bool IsUnderVirtualTop);
