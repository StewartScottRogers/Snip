namespace Snip.Ripgrep.Options.Flags;

/// <summary>Every ripgrep 16.0.0 flag and negation, found by long or short name.</summary>
internal static class RipgrepFlagCatalogue
{
    private static readonly RipgrepFlag[] Flags =
    [
        .. RipgrepInputAndSearchFlags.All,
        .. RipgrepFilterFlags.All,
        .. RipgrepOutputFlags.All,
        .. RipgrepModeFlags.All,
    ];

    private static readonly Dictionary<string, RipgrepFlag> ByLongName =
        Flags.Where(flag => flag.LongName is not null).ToDictionary(flag => flag.LongName!, StringComparer.Ordinal);

    private static readonly Dictionary<char, RipgrepFlag> ByShortName =
        Flags.Where(flag => flag.ShortName is not null).ToDictionary(flag => flag.ShortName!.Value);

    /// <summary>The flag with this long name, or <see langword="null"/>.</summary>
    public static RipgrepFlag? FindLong(string longName) => ByLongName.GetValueOrDefault(longName);

    /// <summary>The flag with this short name, or <see langword="null"/>.</summary>
    public static RipgrepFlag? FindShort(char shortName) => ByShortName.GetValueOrDefault(shortName);
}
