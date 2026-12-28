using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>
/// Which part of a scanned tree gdu's JSON export holds (gdu's <c>exportDir</c>): all of it, the root alone, the
/// largest files under their parent directories, or the tree to a depth. The writer asks for one directory at a time,
/// so no cut copies the tree.
/// </summary>
public abstract class JsonExportShape
{
    /// <summary>Gets the shape of an export of the whole tree, children in the tree's order.</summary>
    public static JsonExportShape Whole { get; } = new WholeTree();

    /// <summary>
    /// Selects what <c>--summarize</c>, <c>--top</c> and <c>--depth</c> leave of an export. Unlike in a listing,
    /// <c>--summarize</c> wins over <c>--top</c>, which wins over <c>--depth</c>. <c>--show-apparent-size</c> and the
    /// sort options change nothing: the top files are always ranked by apparent size.
    /// </summary>
    /// <param name="root">The scanned root directory, with its totals computed.</param>
    /// <param name="options">The options that cut the export.</param>
    /// <param name="cancellationToken">Stops the look for the <c>--top</c> files.</param>
    /// <returns>The shape, for an export of <paramref name="root"/> only.</returns>
    /// <exception cref="OperationCanceledException">The look for the largest files was cancelled.</exception>
    public static JsonExportShape Select(DiskDirectory root, ListingOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(options);
        if (options.Summarize)
        {
            return new RootAlone();
        }

        if (options.Top > 0)
        {
            return new JsonExportTopFiles(root, options.Top, options.DirectorySeparator, cancellationToken);
        }

        return options.Depth > 0 ? new TreeToDepth(options.Depth, new DiskItemOrder(options.DirectorySeparator)) : Whole;
    }

    /// <summary>Gives what the export writes for a directory it holds.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="depth">How many levels below the root it lies.</param>
    internal abstract JsonExportedDirectory Cut(DiskDirectory directory, int depth);

    private sealed class WholeTree : JsonExportShape
    {
        internal override JsonExportedDirectory Cut(DiskDirectory directory, int depth) =>
            JsonExportedDirectory.WithWholeTotals(directory, directory.Children) with { OwnDiskUsage = directory.OwnDiskUsage };
    }

    private sealed class RootAlone : JsonExportShape
    {
        internal override JsonExportedDirectory Cut(DiskDirectory directory, int depth) => JsonExportedDirectory.WithWholeTotals(directory, []);
    }

    // gdu's limitDirByDepth: each level largest disk usage first, whatever the sort options say.
    private sealed class TreeToDepth(int deepest, DiskItemOrder order) : JsonExportShape
    {
        internal override JsonExportedDirectory Cut(DiskDirectory directory, int depth) => JsonExportedDirectory.WithWholeTotals(
            directory,
            depth < deepest ? order.Sort(directory.Children, DiskSortKey.Size, DiskSortOrder.Descending) : []);
    }
}
