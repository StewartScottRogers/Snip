using System.Globalization;

namespace Snip.Gdu.Report.Text;

/// <summary>
/// gdu 6.0.0's <c>BLOCK_SIZE</c> and <c>BLOCKSIZE</c> settings (<c>SetBlockSizeFromEnvironment</c> and
/// <c>parseBlockSize</c>): sizes counted in blocks of a given size, or <c>si</c> prefixes.
/// </summary>
public static class BlockSizeSetting
{
    /// <summary>The variable read first; when it is set, even to an empty value, the other is not read.</summary>
    public const string BlockSizeVariable = "BLOCK_SIZE";

    /// <summary>The variable read when <see cref="BlockSizeVariable"/> is not set.</summary>
    public const string BlocksizeVariable = "BLOCKSIZE";

    private static readonly Dictionary<string, long> UnitMultipliers = new(StringComparer.Ordinal)
    {
        [""] = 1,
        ["k"] = 1L << 10,
        ["K"] = 1L << 10,
        ["Ki"] = 1L << 10,
        ["KiB"] = 1L << 10,
        ["kB"] = 1_000,
        ["M"] = 1L << 20,
        ["Mi"] = 1L << 20,
        ["MiB"] = 1L << 20,
        ["MB"] = 1_000_000,
        ["G"] = 1L << 30,
        ["Gi"] = 1L << 30,
        ["GiB"] = 1L << 30,
        ["GB"] = 1_000_000_000,
        ["T"] = 1L << 40,
        ["Ti"] = 1L << 40,
        ["TiB"] = 1L << 40,
        ["TB"] = 1_000_000_000_000,
        ["P"] = 1L << 50,
        ["Pi"] = 1L << 50,
        ["PiB"] = 1L << 50,
        ["PB"] = 1_000_000_000_000_000,
        ["E"] = 1L << 60,
        ["Ei"] = 1L << 60,
        ["EiB"] = 1L << 60,
        ["EB"] = 1_000_000_000_000_000_000,
    };

    /// <summary>
    /// Applies <c>BLOCK_SIZE</c> (or, when it is not set, <c>BLOCKSIZE</c>) to <paramref name="options"/>
    /// as gdu's text listing does: only when no fixed unit, <c>--no-prefix</c> or <c>--si</c> is in force.
    /// <c>human-readable</c> and a value gdu cannot read change nothing, <c>si</c> turns on SI prefixes,
    /// and a block size sets <see cref="TextListingOptions.BlockSize"/> and <see cref="TextListingOptions.BlockSuffix"/>.
    /// </summary>
    /// <param name="options">The listing options from the command line and config files.</param>
    /// <param name="readVariable">Reads an environment variable, null when it is not set.</param>
    /// <returns>The options with the setting applied.</returns>
    public static TextListingOptions ApplyFromEnvironment(TextListingOptions options, Func<string, string?> readVariable)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(readVariable);
        if (!ReadsEnvironment(options))
        {
            return options;
        }

        string? value = readVariable(BlockSizeVariable) ?? readVariable(BlocksizeVariable);
        return value is null ? options : ApplyValue(options, value);
    }

    private static TextListingOptions ApplyValue(TextListingOptions options, string value)
    {
        if (value == "human-readable")
        {
            return options;
        }

        if (value == "si")
        {
            return options with { UseSIPrefix = true };
        }

        return TryParse(value, out long blockSize, out string suffix)
            ? options with { BlockSize = blockSize, BlockSuffix = suffix }
            : options;
    }

    /// <summary>
    /// gdu's <c>parseBlockSize</c>: an optional count of ASCII digits (at least 1) and an optional unit
    /// (<c>k</c>, <c>K</c>, <c>Ki</c>, <c>KiB</c>, <c>kB</c> ... <c>E</c>, <c>EB</c>). The unit is kept as
    /// <paramref name="suffix"/> only when no count was given.
    /// </summary>
    /// <param name="value">The setting's value.</param>
    /// <param name="blockSize">The block size in bytes, or 0 when the value is not one gdu reads.</param>
    /// <param name="suffix">The text printed after each block count, empty when a count was given.</param>
    /// <returns>Whether <paramref name="value"/> is a block size gdu reads.</returns>
    public static bool TryParse(string value, out long blockSize, out string suffix)
    {
        ArgumentNullException.ThrowIfNull(value);
        blockSize = 0;
        suffix = string.Empty;
        int digitCount = CountLeadingDigits(value);
        string unit = value[digitCount..];
        if (value.Length == 0
            || !TryReadCount(value[..digitCount], out long count)
            || !UnitMultipliers.TryGetValue(unit, out long multiplier)
            || count > long.MaxValue / multiplier)
        {
            return false;
        }

        blockSize = count * multiplier;
        suffix = digitCount == 0 ? unit : string.Empty;
        return true;
    }

    private static bool ReadsEnvironment(TextListingOptions options) =>
        options.FixedUnit == FixedSizeUnit.None && !options.NoPrefix && !options.UseSIPrefix;

    private static int CountLeadingDigits(string value)
    {
        int index = 0;
        while (index < value.Length && char.IsAsciiDigit(value[index]))
        {
            index++;
        }

        return index;
    }

    private static bool TryReadCount(string digits, out long count)
    {
        if (digits.Length == 0)
        {
            count = 1;
            return true;
        }

        return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out count) && count >= 1;
    }
}
