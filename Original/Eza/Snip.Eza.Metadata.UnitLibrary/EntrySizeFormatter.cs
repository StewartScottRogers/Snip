using System.Globalization;

namespace Snip.Eza.Metadata;

/// <summary>Writes eza's size and blocksize columns, as measured from eza 0.23.5.</summary>
public static class EntrySizeFormatter
{
    private static readonly string[] DecimalPrefixes = ["k", "M", "G", "T", "P", "E"];
    private static readonly string[] BinaryPrefixes = ["Ki", "Mi", "Gi", "Ti", "Pi", "Ei"];

    /// <summary>Writes the size column: a device's <c>major,minor</c>, else <see cref="EntryMetadata.ShownBytes"/>, or <c>-</c> for none.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="format">Decimal, binary or bytes.</param>
    /// <returns>The column text, unpadded.</returns>
    public static string FormatSize(EntryMetadata entry, SizeFormat format) => (entry ?? throw new ArgumentNullException(nameof(entry))).SizedKind switch
    {
        EntryKind.CharacterDevice or EntryKind.BlockDevice => string.Create(CultureInfo.InvariantCulture, $"{entry.DeviceMajor},{entry.DeviceMinor}"),
        _ => FormatShown(entry.ShownBytes, format),
    };

    /// <summary>Writes the blocksize column (<c>-S</c>): <see cref="EntryMetadata.ShownBlocks"/> as a size, or <c>-</c> for none.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="format">Decimal, binary or bytes.</param>
    /// <returns>The column text, unpadded.</returns>
    public static string FormatBlocks(EntryMetadata entry, SizeFormat format) =>
        FormatShown((entry ?? throw new ArgumentNullException(nameof(entry))).ShownBlocks, format);

    /// <summary>
    /// Writes a byte count: below the base as whole bytes, else divided down to a prefix, with one decimal
    /// below 10 (ties to even) and none from 10 (ties away from zero); thousands are separated by commas.
    /// </summary>
    /// <param name="bytes">The byte count.</param>
    /// <param name="format">Decimal, binary or bytes.</param>
    /// <returns>The size text, such as <c>6</c>, <c>2.0k</c>, <c>2.0Ki</c> or <c>2,000</c>.</returns>
    public static string FormatBytes(long bytes, SizeFormat format)
    {
        double unitBase = format == SizeFormat.Binary ? 1024 : 1000;
        if (format == SizeFormat.Bytes || bytes < unitBase)
        {
            return bytes.ToString("#,0", CultureInfo.InvariantCulture);
        }

        string[] prefixes = format == SizeFormat.Binary ? BinaryPrefixes : DecimalPrefixes;
        double value = bytes;
        int prefix = -1;
        while (value >= unitBase)
        {
            value /= unitBase;
            prefix++;
        }

        return FormatScaled(value) + prefixes[prefix];
    }

    private static string FormatShown(long? bytes, SizeFormat format) => bytes is long shown ? FormatBytes(shown, format) : "-";

    private static string FormatScaled(double value)
    {
        if (value >= 10)
        {
            return Math.Round(value, MidpointRounding.AwayFromZero).ToString("#,0", CultureInfo.InvariantCulture);
        }

        // An exact tie at one decimal (x.25, x.75) is the only one a double can hold; eza rounds it to even.
        bool tie = Math.Floor(value * 4) == value * 4 && Math.Floor(value * 2) != value * 2;
        double rounded = tie ? Math.Round(value, 1, MidpointRounding.ToEven) : value;
        return rounded.ToString("F1", CultureInfo.InvariantCulture);
    }
}
