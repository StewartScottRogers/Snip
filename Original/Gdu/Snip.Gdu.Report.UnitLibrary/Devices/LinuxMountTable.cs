using System.Globalization;

namespace Snip.Gdu.Report.Devices;

/// <summary>Reads <c>/proc/self/mountinfo</c> as gdu does (its <c>readMountsFile</c> and <c>visibleMounts</c>).</summary>
internal static class LinuxMountTable
{
    // The fields before the "-" are at least the mount's id, its parent's, the device number, the root, the mount point and the options.
    private const int LeastFieldsBeforeSeparator = 6;

    private sealed record Row(string Id, string ParentId, MountEntry Mount);

    /// <summary>Reads the mounts that can be reached: one that another mount covers is left out, with every mount under it.</summary>
    /// <param name="table">The table's text. A line that is not a mount is passed over.</param>
    /// <returns>The mounts in the table's order.</returns>
    public static IReadOnlyList<MountEntry> Parse(string table)
    {
        List<Row> rows = [.. table.Split('\n').Select(RowOf).OfType<Row>()];
        Dictionary<string, Row> byId = [];
        foreach (Row row in rows)
        {
            byId[row.Id] = row;
        }

        HashSet<Row> covered = CoveredRows(rows, byId);
        return [.. rows.Where(row => IsReachable(row, byId, covered)).Select(row => row.Mount)];
    }

    private static HashSet<Row> CoveredRows(List<Row> rows, Dictionary<string, Row> byId)
    {
        HashSet<Row> covered = new(ReferenceEqualityComparer.Instance);
        foreach (Row row in rows)
        {
            if (ParentOf(row, byId) is Row parent && parent.Mount.MountPoint == row.Mount.MountPoint)
            {
                covered.Add(parent);
            }
        }

        return covered;
    }

    private static Row? RowOf(string line)
    {
        string[] fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        int separator = Array.IndexOf(fields, "-");
        if (separator < LeastFieldsBeforeSeparator || fields.Length < separator + 4)
        {
            return null;
        }

        // gdu undoes the kernel's escape of a space alone, and only in the mount point.
        string mountPoint = fields[4].Replace(@"\040", " ", StringComparison.Ordinal);
        MountEntry mount = new(fields[separator + 2], mountPoint, fields[separator + 1]) { FileSystemNumber = NumberOf(fields[2]) };
        return new Row(fields[0], fields[1], mount);
    }

    // The table has major:minor, and a file's status the two in one number (Go's unix.Mkdev).
    private static ulong? NumberOf(string field)
    {
        string[] parts = field.Split(':');
        return parts.Length == 2
            && uint.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out uint major)
            && uint.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out uint minor)
            ? ((ulong)(major & 0xFFFFF000) << 32) | ((ulong)(major & 0xFFF) << 8) | ((ulong)(minor & 0xFFFFFF00) << 12) | (minor & 0xFF)
            : null;
    }

    private static Row? ParentOf(Row row, Dictionary<string, Row> byId) =>
        byId.TryGetValue(row.ParentId, out Row? parent) && !ReferenceEquals(parent, row) ? parent : null;

    private static bool IsReachable(Row row, Dictionary<string, Row> byId, HashSet<Row> covered)
    {
        if (covered.Contains(row))
        {
            return false;
        }

        // Counted, so that mounts naming each other as parent end the walk.
        Row current = row;
        for (int steps = 0; steps < byId.Count && ParentOf(current, byId) is Row parent; steps++)
        {
            if (covered.Contains(parent) && parent.Mount.MountPoint != current.Mount.MountPoint)
            {
                return false;
            }

            current = parent;
        }

        return true;
    }
}
