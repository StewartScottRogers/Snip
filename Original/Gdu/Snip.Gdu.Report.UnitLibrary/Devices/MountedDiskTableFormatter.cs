using System.Globalization;
using System.Text;
using Snip.Gdu.Report.Text;

namespace Snip.Gdu.Report.Devices;

/// <summary>Prints the mounted disks as gdu's non-interactive mode prints them to a pipe (its <c>ListDevices</c>): a heading, then one line a disk.</summary>
public static class MountedDiskTableFormatter
{
    private const int SizeWidth = 9;

    private const int PercentWidth = 5;

    // gdu makes the first column as wide as "Devices", one more than its heading "Device".
    private const int LeastDeviceWidth = 7;

    /// <summary>Formats the disks in the order given.</summary>
    /// <param name="disks">The disks.</param>
    /// <param name="options">How each size is shown.</param>
    /// <returns>The table's text, each line ending in <c>\n</c>.</returns>
    public static string Format(IReadOnlyList<MountedDisk> disks, TextListingOptions options)
    {
        ArgumentNullException.ThrowIfNull(disks);
        ArgumentNullException.ThrowIfNull(options);

        // gdu measures a name in bytes and pads it in characters, so a name beyond ASCII widens the column.
        int deviceWidth = disks.Select(disk => Encoding.UTF8.GetByteCount(disk.Device)).Append(LeastDeviceWidth).Max();
        StringBuilder text = new();
        AppendLine(text, deviceWidth, ["Device", "Size", "Used", "Free", "Used%", "Mount point"]);
        foreach (MountedDisk disk in disks)
        {
            DiskCapacity capacity = disk.Capacity;
            AppendLine(
                text,
                deviceWidth,
                [
                    disk.Device,
                    DiskSizeText.Format(capacity.Size, options),
                    DiskSizeText.Format(capacity.Used, options),
                    DiskSizeText.Format(capacity.Free, options),
                    UsedPercent(capacity),
                    disk.MountPoint,
                ]);
        }

        return text.ToString();
    }

    private static void AppendLine(StringBuilder text, int deviceWidth, string[] columns)
    {
        text.Append(' ', deviceWidth - columns[0].EnumerateRunes().Count()).Append(columns[0]).Append(' ')
            .Append(columns[1].PadLeft(SizeWidth)).Append(' ')
            .Append(columns[2].PadLeft(SizeWidth)).Append(' ')
            .Append(columns[3].PadLeft(SizeWidth)).Append(' ')
            .Append(columns[4].PadLeft(PercentWidth)).Append(' ')
            .Append(columns[5]).Append('\n');
    }

    private static string UsedPercent(DiskCapacity capacity)
    {
        double percent = capacity.Size > 0
            ? Math.Round((double)capacity.Used / capacity.Size * 100, MidpointRounding.AwayFromZero)
            : 0;
        return percent.ToString("F0", CultureInfo.InvariantCulture) + "%";
    }
}
