using System.Globalization;
using System.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>
/// Writes a scanned tree in gdu 6.0.0's JSON export format (<c>-o</c>): the header line with the time of writing,
/// then the root directory under its full path and every item on its own line, children in the tree's order.
/// A directory writes its own disk usage as <c>dsize</c> and its totals as <c>gdu_asize</c>, <c>gdu_dsize</c> and
/// <c>items</c>; a file writes <c>asize</c> and <c>dsize</c> when above zero. Zero modification times are left out.
/// </summary>
public static class JsonAnalysisWriter
{
    /// <summary>The version gdu writes in the header, the pinned release's.</summary>
    public const string GduVersion = "v6.0.0";

    /// <summary>Writes the export of a directory tree.</summary>
    /// <param name="root">The scanned root directory.</param>
    /// <param name="attributes">The attributes to write.</param>
    /// <param name="timeProvider">The clock the header's timestamp is read from.</param>
    /// <returns>The export, ending in a line feed.</returns>
    public static string Write(DiskDirectory root, JsonExportAttributes attributes, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(timeProvider);
        StringBuilder output = new();
        output.Append("[1,2,{\"progname\":\"gdu\",\"progver\":\"").Append(GduVersion).Append("\",\"timestamp\":")
            .Append(timeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)).Append("},\n");
        AppendDirectory(output, root, root.FullPath, attributes);
        return output.Append("]\n").ToString();
    }

    private static void AppendDirectory(StringBuilder output, DiskDirectory directory, string name, JsonExportAttributes attributes)
    {
        output.Append("[{\"name\":");
        GoJsonString.Append(output, name);
        AppendNumberIf(output, attributes.Includes("dsize") && directory.OwnDiskUsage > 0, "dsize", directory.OwnDiskUsage);
        AppendNumberIf(output, attributes.Includes("asize"), "gdu_asize", directory.ApparentSize);
        AppendNumberIf(output, attributes.Includes("dsize"), "gdu_dsize", directory.DiskUsage);
        AppendNumberIf(output, attributes.Includes("items"), "items", directory.ItemCount);
        AppendModificationTime(output, directory, attributes);
        output.Append(directory.Flag == DiskItemFlag.ReadError ? ",\"read_error\":true}" : "}");
        output.Append(directory.Children.Count > 0 ? ",\n" : "\n");
        for (int index = 0; index < directory.Children.Count; index++)
        {
            output.Append(index > 0 ? ",\n" : string.Empty);
            AppendItem(output, directory.Children[index], attributes);
        }

        output.Append(']');
    }

    private static void AppendItem(StringBuilder output, DiskItem item, JsonExportAttributes attributes)
    {
        if (item is DiskDirectory directory)
        {
            AppendDirectory(output, directory, directory.Name, attributes);
            return;
        }

        AppendFile(output, (DiskFile)item, attributes);
    }

    private static void AppendFile(StringBuilder output, DiskFile file, JsonExportAttributes attributes)
    {
        output.Append("{\"name\":");
        GoJsonString.Append(output, file.Name);
        AppendNumberIf(output, attributes.Includes("asize") && file.ApparentSize > 0, "asize", file.ApparentSize);
        AppendNumberIf(output, attributes.Includes("dsize") && file.DiskUsage > 0, "dsize", file.DiskUsage);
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
