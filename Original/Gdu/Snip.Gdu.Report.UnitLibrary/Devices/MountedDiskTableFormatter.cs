using System.Globalization;
using System.Text;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Report.Text.Colour;

namespace Snip.Gdu.Report.Devices;

/// <summary>Prints the mounted disks as gdu's non-interactive mode prints them (its <c>ListDevices</c>): a heading, then one line a disk.</summary>
public static class MountedDiskTableFormatter
{
    private const int SizeWidth = 9;

    private const int PercentWidth = 5;

    // At a terminal gdu pads the painted text, escapes included; its heading keeps the plain widths.
    private const int PaintedSizeWidth = 20;

    private const int PaintedPercentWidth = 16;

    // gdu makes the first column as wide as "Devices", one more than its heading "Device".
    private const int LeastDeviceWidth = 7;

    /// <summary>Formats the disks in the order given.</summary>
    /// <param name="disks">The disks.</param>
    /// <param name="options">How each size and name is shown.</param>
    /// <param name="colours">How sizes and percentages are painted at a terminal, or <see langword="null"/> for the table gdu prints to a pipe.</param>
    /// <returns>The table's text, each line ending in <c>\n</c>.</returns>
    public static string Format(IReadOnlyList<MountedDisk> disks, TextListingOptions options, BoldColourText? colours = null)
    {
        ArgumentNullException.ThrowIfNull(disks);
        ArgumentNullException.ThrowIfNull(options);

        string[] devices = [.. disks.Select(disk => options.Shown(disk.Device))];

        // gdu measures a name in bytes and pads it in characters, so a name beyond ASCII widens the column.
        int deviceWidth = devices.Select(Encoding.UTF8.GetByteCount).Append(LeastDeviceWidth).Max();
        StringBuilder text = new();
        AppendLine(text, deviceWidth, SizeWidth, PercentWidth, ["Device", "Size", "Used", "Free", "Used%", "Mount point"]);
        foreach ((MountedDisk disk, string device) in disks.Zip(devices))
        {
            DiskCapacity capacity = disk.Capacity;
            AppendLine(
                text,
                deviceWidth,
                colours is null ? SizeWidth : PaintedSizeWidth,
                colours is null ? PercentWidth : PaintedPercentWidth,
                [
                    device,
                    SizeOf(capacity.Size, options, colours),
                    SizeOf(capacity.Used, options, colours),
                    SizeOf(capacity.Free, options, colours),
                    colours is null ? UsedPercent(capacity) : colours.Red(UsedPercent(capacity)),
                    options.Shown(disk.MountPoint),
                ]);
        }

        return text.ToString();
    }

    private static void AppendLine(StringBuilder text, int deviceWidth, int sizeWidth, int percentWidth, string[] columns)
    {
        text.Append(' ', deviceWidth - columns[0].EnumerateRunes().Count()).Append(columns[0]).Append(' ')
            .Append(columns[1].PadLeft(sizeWidth)).Append(' ')
            .Append(columns[2].PadLeft(sizeWidth)).Append(' ')
            .Append(columns[3].PadLeft(sizeWidth)).Append(' ')
            .Append(columns[4].PadLeft(percentWidth)).Append(' ')
            .Append(columns[5]).Append('\n');
    }

    private static string SizeOf(long size, TextListingOptions options, BoldColourText? colours) =>
        colours is null ? DiskSizeText.Format(size, options) : ColouredSizeText.FormatSize(size, options, colours);

    private static string UsedPercent(DiskCapacity capacity)
    {
        double percent = capacity.Size > 0
            ? Math.Round((double)capacity.Used / capacity.Size * 100, MidpointRounding.AwayFromZero)
            : 0;
        return percent.ToString("F0", CultureInfo.InvariantCulture) + "%";
    }
}
