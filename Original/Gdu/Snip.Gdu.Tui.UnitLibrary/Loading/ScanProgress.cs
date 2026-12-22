namespace Snip.Gdu.Tui.Loading;

/// <summary>How far a scan is.</summary>
/// <param name="ItemCount">The items found.</param>
/// <param name="DiskUsage">Their disk usage in bytes.</param>
/// <param name="RootNumber">Which root is being scanned, from 1.</param>
internal readonly record struct ScanProgress(long ItemCount, long DiskUsage, int RootNumber);
