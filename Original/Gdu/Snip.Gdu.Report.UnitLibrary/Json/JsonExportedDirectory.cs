using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>What an export writes for one directory once <see cref="JsonExportShape"/> has cut the tree.</summary>
/// <param name="OwnDiskUsage">Its own disk usage; 0 in a cut export, where gdu does not copy it, so <c>dsize</c> is left out.</param>
/// <param name="ApparentSize">Its total apparent size.</param>
/// <param name="DiskUsage">Its total disk usage.</param>
/// <param name="ItemCount">Its total item count.</param>
/// <param name="Children">The children to write, in order.</param>
internal readonly record struct JsonExportedDirectory(long OwnDiskUsage, long ApparentSize, long DiskUsage, long ItemCount, IReadOnlyList<DiskItem> Children)
{
    /// <summary>Gives a directory in a cut export: the totals it has in the whole tree over the children the cut keeps.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="children">The children the cut keeps.</param>
    public static JsonExportedDirectory WithWholeTotals(DiskDirectory directory, IReadOnlyList<DiskItem> children) =>
        new(0, directory.ApparentSize, directory.DiskUsage, directory.ItemCount, children);
}
