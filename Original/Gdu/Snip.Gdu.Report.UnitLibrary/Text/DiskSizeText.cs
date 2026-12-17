using System.Globalization;

namespace Snip.Gdu.Report.Text;

/// <summary>Formats a size as gdu's listing shows it (gdu's <c>formatSize</c> and <c>SplitSize</c>).</summary>
public static class DiskSizeText
{
    private static readonly (double Base, string Unit)[] BinaryUnits =
    [
        (1L << 60, " EiB"), (1L << 50, " PiB"), (1L << 40, " TiB"), (1L << 30, " GiB"), (1L << 20, " MiB"), (1L << 10, " KiB"),
    ];

    private static readonly (double Base, string Unit)[] DecimalUnits =
    [
        (1e18, " EB"), (1e15, " PB"), (1e12, " TB"), (1e9, " GB"), (1e6, " MB"), (1e3, " kB"),
    ];

    /// <summary>Formats a size: the raw number under <c>--no-prefix</c>, a rounded-up block count under <c>BLOCK_SIZE</c>, the fixed unit, or else the largest prefix the size reaches with one decimal (bytes below it).</summary>
    /// <param name="size">The size in bytes.</param>
    /// <param name="options">The listing's options.</param>
    /// <returns>The size as gdu shows it: <c>5.9 KiB</c>, <c>1023 B</c>, <c>1.0 kB</c>, <c>6000</c>.</returns>
    public static string Format(long size, TextListingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.NoPrefix)
        {
            return size.ToString(CultureInfo.InvariantCulture);
        }

        if (options.BlockSize > 0)
        {
            return FormatBlocks(size, options.BlockSize) + options.BlockSuffix;
        }

        (double Base, string Unit)[] units = options.UseSIPrefix ? DecimalUnits : BinaryUnits;
        if (options.FixedUnit != FixedSizeUnit.None)
        {
            (double fixedBase, string fixedUnit) = units[units.Length - (int)options.FixedUnit];
            return GoOneDecimalText.Format(size / fixedBase) + fixedUnit;
        }

        return FormatWithPrefix(size, units);
    }

    private static string FormatBlocks(long size, long blockSize)
    {
        long blocks = size / blockSize;
        if (size > 0 && size % blockSize != 0)
        {
            blocks++;
        }

        return blocks.ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatWithPrefix(long size, (double Base, string Unit)[] units)
    {
        double absolute = Math.Abs((double)size);
        foreach ((double unitBase, string unit) in units)
        {
            if (absolute >= unitBase)
            {
                return GoOneDecimalText.Format(size / unitBase) + unit;
            }
        }

        return size.ToString(CultureInfo.InvariantCulture) + " B";
    }
}
