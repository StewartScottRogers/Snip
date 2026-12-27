using System.Globalization;

namespace Snip.Eza.Metadata;

/// <summary>Writes eza's size and blocksize columns, as measured from eza 0.23.5's Windows and Linux builds.</summary>
public static class EntrySizeFormatter
{
    private static readonly string[] DecimalPrefixes = ["k", "M", "G", "T", "P", "E"];
    private static readonly string[] BinaryPrefixes = ["Ki", "Mi", "Gi", "Ti", "Pi", "Ei"];

    /// <summary>Writes the size column: a device's <c>major,minor</c>, else <see cref="EntryMetadata.ShownBytes"/>, or <c>-</c> for none.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="format">Decimal, binary or bytes.</param>
    /// <param name="groupsDigits">Whether thousands are separated by commas (on Windows).</param>
    /// <returns>The column text, unpadded.</returns>
    public static string FormatSize(EntryMetadata entry, SizeFormat format, bool groupsDigits) => (entry ?? throw new ArgumentNullException(nameof(entry))).SizedKind switch
    {
        EntryKind.CharacterDevice or EntryKind.BlockDevice => string.Create(CultureInfo.InvariantCulture, $"{entry.DeviceMajor},{entry.DeviceMinor}"),
        _ => FormatShown(entry.ShownBytes, format, groupsDigits),
    };

    /// <summary>Writes the blocksize column (<c>-S</c>): <see cref="EntryMetadata.ShownBlocks"/> as a size, or <c>-</c> for none.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="format">Decimal, binary or bytes.</param>
    /// <param name="groupsDigits">Whether thousands are separated by commas (on Windows).</param>
    /// <returns>The column text, unpadded.</returns>
    public static string FormatBlocks(EntryMetadata entry, SizeFormat format, bool groupsDigits) =>
        FormatShown((entry ?? throw new ArgumentNullException(nameof(entry))).ShownBlocks, format, groupsDigits);

    /// <summary>
    /// Writes a byte count: below the base as whole bytes, else divided down to a prefix, with one decimal
    /// below 10 (ties to even) and none from 10 (ties away from zero). Thousands are separated by commas only when asked,
    /// as eza's Windows build does and its Linux build does not.
    /// </summary>
    /// <param name="bytes">The byte count.</param>
    /// <param name="format">Decimal, binary or bytes.</param>
    /// <param name="groupsDigits">Whether thousands are separated by commas (on Windows).</param>
    /// <returns>The size text, such as <c>6</c>, <c>2.0k</c>, <c>2.0Ki</c>, <c>2,000</c> or <c>2000</c>.</returns>
    public static string FormatBytes(long bytes, SizeFormat format, bool groupsDigits)
    {
        double unitBase = format == SizeFormat.Binary ? 1024 : 1000;
        if (format == SizeFormat.Bytes || bytes < unitBase)
        {
            return FormatWhole(bytes, groupsDigits);
        }

        string[] prefixes = format == SizeFormat.Binary ? BinaryPrefixes : DecimalPrefixes;
        double value = bytes;
        int prefix = -1;
        while (value >= unitBase)
        {
            value /= unitBase;
            prefix++;
        }

        return FormatScaled(value, groupsDigits) + prefixes[prefix];
    }

    private static string FormatShown(long? bytes, SizeFormat format, bool groupsDigits) => bytes is long shown ? FormatBytes(shown, format, groupsDigits) : "-";

    private static string FormatWhole(IFormattable whole, bool groupsDigits) => whole.ToString(groupsDigits ? "#,0" : "0", CultureInfo.InvariantCulture);

    private static string FormatScaled(double value, bool groupsDigits)
    {
        if (value >= 10)
        {
            return FormatWhole(Math.Round(value, MidpointRounding.AwayFromZero), groupsDigits);
        }

        // An exact tie at one decimal (x.25, x.75) is the only one a double can hold; eza rounds it to even.
        bool tie = Math.Floor(value * 4) == value * 4 && Math.Floor(value * 2) != value * 2;
        double rounded = tie ? Math.Round(value, 1, MidpointRounding.ToEven) : value;
        return rounded.ToString("F1", CultureInfo.InvariantCulture);
    }
}
