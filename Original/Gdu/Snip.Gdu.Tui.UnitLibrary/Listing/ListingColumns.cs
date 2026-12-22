namespace Snip.Gdu.Tui.Listing;

/// <summary>Which columns and sizes the listing shows; the a, B, c and m keys turn them on and off.</summary>
/// <param name="ShowApparentSize">Apparent sizes, not disk usage.</param>
/// <param name="ShowRelativeSize">Bars relative to the largest item, not to the sum.</param>
/// <param name="ShowItemCount">The item count column.</param>
/// <param name="ShowModificationTime">The modification time column.</param>
internal readonly record struct ListingColumns(bool ShowApparentSize, bool ShowRelativeSize, bool ShowItemCount, bool ShowModificationTime);
