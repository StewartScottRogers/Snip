using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// Where an item of the tree is on the disk, read from the tree before the disk is touched: a scanned root and the names
/// that lead from it to the item. It can only lie inside that root, whatever names an imported report holds.
/// </summary>
/// <param name="Root">The scanned root's path.</param>
/// <param name="Names">The names below it, the item's own last.</param>
/// <param name="Subdirectories">The names of the item's subdirectories, in the tree's order; none for a browsed archive, which is a file on the disk.</param>
internal sealed record DeletionTarget(string Root, IReadOnlyList<string> Names, IReadOnlyList<string> Subdirectories)
{
    /// <summary>gdu's refusal of a scanned root.</summary>
    public const string RootRefusal = "a scanned root cannot be removed";

    /// <summary>gdu's refusal of a name that could lead out of its directory.</summary>
    public const string NameRefusal = "the item name is not a single path element";

    /// <summary>gdu's refusal of an item that such a name above it could take out of the root.</summary>
    public const string OutsideRefusal = "the item is outside the scanned roots";

    /// <summary>gdu's refusal of an item in a browsed archive, whatever is on the disk at the path it is shown with, and of emptying an archive.</summary>
    public const string ArchiveRefusal = "items inside a browsed archive cannot be changed";

    /// <summary>Snip's refusal of a name or a name above it that .NET would take for another file's (ADR-0297).</summary>
    public const string BytesRefusal = "snip cannot yet delete or empty an item whose path is not valid UTF-8";

    private static readonly string[] NotNames = ["", ".", ".."];

    /// <summary>Tells whether an item is one of the scanned roots.</summary>
    /// <param name="item">The item.</param>
    public static bool IsRoot(DiskItem item) => item.Parent is null || DiskItemOrder.IsVirtualTop(item.Parent);

    /// <summary>Finds where an item is.</summary>
    /// <param name="item">The item.</param>
    /// <param name="isWindows">Whether names follow Windows.</param>
    /// <param name="refusal">The reason to leave the item alone, or <see langword="null"/>.</param>
    /// <returns>The target, or <see langword="null"/> when it is refused.</returns>
    public static DeletionTarget? Of(DiskItem item, bool isWindows, out string? refusal)
    {
        List<string> names = [];
        DiskItem above = item;
        while (!IsRoot(above))
        {
            names.Insert(0, above.Name);
            above = above.Parent!;
        }

        refusal = (item.LiesInArchive ? ArchiveRefusal : null) ?? RefusalOf(names, isWindows) ?? BytesRefusalOf([above.FullPath, .. names], isWindows);
        return refusal is null ? new DeletionTarget(above.FullPath, names, SubdirectoriesOf(item)) : null;
    }

    private static string[] SubdirectoriesOf(DiskItem item) =>
        item is DiskDirectory { IsOfArchive: false } directory ? [.. directory.Children.OfType<DiskDirectory>().Select(child => child.Name)] : [];

    /// <summary>Tells whether a name can only be that of an entry of its directory.</summary>
    /// <param name="name">The name.</param>
    /// <param name="isWindows">Whether it follows Windows, where a drive or a backslash leads elsewhere too.</param>
    public static bool IsEntryName(string name, bool isWindows) =>
        !NotNames.Contains(name) && !name.AsSpan().ContainsAny(isWindows ? "/\0\\" : "/\0") && !(isWindows && name.IndexOf(':') == 1);

    private static string? RefusalOf(List<string> names, bool isWindows)
    {
        if (names.Count == 0)
        {
            return RootRefusal;
        }

        if (!IsEntryName(names[^1], isWindows))
        {
            return NameRefusal;
        }

        return names.TrueForAll(name => IsEntryName(name, isWindows)) ? null : OutsideRefusal;
    }

    private static string? BytesRefusalOf(List<string> parts, bool isWindows) =>
        !isWindows && parts.Exists(PathBytes.HasByteOutsideUtf8) ? BytesRefusal : null;
}
