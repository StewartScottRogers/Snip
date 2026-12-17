namespace Snip.Miller.Options;

/// <summary>Miller's legacy flags, accepted and ignored so old scripts keep working.</summary>
internal static class MillerLegacyFlags
{
    private static readonly string[] Names =
    [
        "--mmap", "--no-mmap", "--jsonx", "--ojsonx", "--jknquoteint", "--jquoteall",
        "--json-fatal-arrays-on-input", "--json-map-arrays-on-input", "--json-skip-arrays-on-input",
        "--vflatsep", "--quote-none", "--quote-minimal", "--quote-numeric", "--quote-original",
    ];

    /// <summary>Gets the section's flags.</summary>
    public static IEnumerable<MillerFlag> Flags => Names.Select(name => MillerFlagBuilder.Skip(name, 1));
}
