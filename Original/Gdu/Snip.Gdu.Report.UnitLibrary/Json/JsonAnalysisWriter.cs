using System.Globalization;
using System.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>
/// Writes a scanned tree in gdu 6.0.0's JSON export format (<c>-o</c>): the header line with the time of writing,
/// then the root directory under its full path and every item its shape keeps (<see cref="JsonExportShape"/>) on its own line.
/// A directory writes its own disk usage as <c>dsize</c>, when above zero, and its totals as <c>gdu_asize</c>, <c>gdu_dsize</c> and
/// <c>items</c>, and its device as <c>dev</c> where that is not the one of the directory above it; a file writes <c>asize</c>, <c>dsize</c> and <c>shsize</c> when above zero. Zero modification times are left out.
/// </summary>
public static class JsonAnalysisWriter
{
    /// <summary>The version gdu writes in the header, the pinned release's.</summary>
    public const string GduVersion = "v6.0.0";

    /// <summary>Writes the export of a whole directory tree.</summary>
    /// <param name="root">The scanned root directory.</param>
    /// <param name="attributes">The attributes to write.</param>
    /// <param name="timeProvider">The clock the header's timestamp is read from.</param>
    /// <returns>The export, ending in a line feed.</returns>
    public static string Write(DiskDirectory root, JsonExportAttributes attributes, TimeProvider timeProvider) =>
        Write(root, JsonExportShape.Whole, attributes, timeProvider);

    /// <summary>Writes the export of the part of a directory tree that a shape keeps.</summary>
    /// <param name="root">The scanned root directory.</param>
    /// <param name="shape">Which part of the tree to write.</param>
    /// <param name="attributes">The attributes to write.</param>
    /// <param name="timeProvider">The clock the header's timestamp is read from.</param>
    /// <returns>The export, ending in a line feed.</returns>
    public static string Write(DiskDirectory root, JsonExportShape shape, JsonExportAttributes attributes, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(timeProvider);
        StringBuilder output = new();
        output.Append("[1,2,{\"progname\":\"gdu\",\"progver\":\"").Append(GduVersion).Append("\",\"timestamp\":")
            .Append(timeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)).Append("},\n");
        AppendTree(output, root, shape, attributes);
        return output.Append("]\n").ToString();
    }

    // The directories still open are kept on the heap, so a deep tree cannot use up the stack.
    private static void AppendTree(StringBuilder output, DiskDirectory root, JsonExportShape shape, JsonExportAttributes attributes)
    {
        Stack<(IReadOnlyList<DiskItem> Children, int Next)> open = new([(AppendDirectoryLine(output, root, isTop: true, shape.Cut(root, 0), attributes), 0)]);
        while (open.TryPop(out (IReadOnlyList<DiskItem> Children, int Next) directory))
        {
            if (directory.Next == directory.Children.Count)
            {
                output.Append(']');
                continue;
            }

            output.Append(directory.Next > 0 ? ",\n" : string.Empty);
            open.Push((directory.Children, directory.Next + 1));
            if (directory.Children[directory.Next] is DiskDirectory child)
            {
                open.Push((AppendDirectoryLine(output, child, isTop: false, shape.Cut(child, open.Count), attributes), 0));
                continue;
            }

            AppendFile(output, (DiskFile)directory.Children[directory.Next], attributes);
        }
    }

    // Opens the directory's array with its own line, and returns the children to write in it.
    private static IReadOnlyList<DiskItem> AppendDirectoryLine(StringBuilder output, DiskDirectory directory, bool isTop, JsonExportedDirectory exported, JsonExportAttributes attributes)
    {
        output.Append("[{\"name\":");
        GoJsonString.Append(output, isTop ? directory.FullPath : directory.Name);
        AppendNumberIf(output, attributes.Includes("dsize") && exported.OwnDiskUsage > 0, "dsize", exported.OwnDiskUsage);
        AppendNumberIf(output, attributes.Includes("asize"), "gdu_asize", exported.ApparentSize);
        AppendNumberIf(output, attributes.Includes("dsize"), "gdu_dsize", exported.DiskUsage);
        AppendNumberIf(output, attributes.Includes("items"), "items", exported.ItemCount);
        AppendModificationTime(output, directory, attributes);
        AppendDeviceWhereItChanges(output, directory, isTop, attributes);
        output.Append(directory.Flag == DiskItemFlag.ReadError ? ",\"read_error\":true}" : "}");
        output.Append(exported.Children.Count > 0 ? ",\n" : "\n");
        return exported.Children;
    }

    // As in gdu, never on the top directory of an export; any other written without one lies on the device of the directory above it.
    private static void AppendDeviceWhereItChanges(StringBuilder output, DiskDirectory directory, bool isTop, JsonExportAttributes attributes)
    {
        if (!isTop && attributes.Includes("dev") && directory.Device != directory.Parent!.Device)
        {
            output.Append(",\"dev\":").Append(directory.Device.ToString(CultureInfo.InvariantCulture));
        }
    }

    private static void AppendFile(StringBuilder output, DiskFile file, JsonExportAttributes attributes)
    {
        output.Append("{\"name\":");
        GoJsonString.Append(output, file.Name);
        AppendNumberIf(output, attributes.Includes("asize") && file.ApparentSize > 0, "asize", file.ApparentSize);
        AppendNumberIf(output, attributes.Includes("dsize") && file.DiskUsage > 0, "dsize", file.DiskUsage);
        AppendNumberIf(output, attributes.Includes("shsize") && file.SharedUsage > 0, "shsize", file.SharedUsage);
        AppendModificationTime(output, file, attributes);
        AppendFlags(output, file, attributes);
        output.Append('}');
    }

    private static void AppendFlags(StringBuilder output, DiskFile file, JsonExportAttributes attributes)
    {
        output.Append(attributes.Includes("notreg") && file.Flag == DiskItemFlag.NotRegular ? ",\"notreg\":true" : string.Empty);
        if (attributes.Includes("ino") && file.Flag == DiskItemFlag.HardLink)
        {
            output.Append(",\"ino\":").Append(file.Inode.GetValueOrDefault().ToString(CultureInfo.InvariantCulture)).Append(",\"hlnkc\":true");
        }
    }

    private static void AppendModificationTime(StringBuilder output, DiskItem item, JsonExportAttributes attributes) =>
        AppendNumberIf(output, attributes.Includes("mtime") && item.ModificationTime != default, "mtime", item.ModificationTime.ToUnixTimeSeconds());

    private static void AppendNumberIf(StringBuilder output, bool condition, string key, long value)
    {
        if (condition)
        {
            output.Append(",\"").Append(key).Append("\":").Append(value.ToString(CultureInfo.InvariantCulture));
        }
    }
}
