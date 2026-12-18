namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>
/// <see cref="BabelCldrData"/> read into the lookups Babel 2.19.0 builds from its <c>global.dat</c> and
/// <c>locale-data</c> directory (<c>get_global</c>, <c>locale_identifiers</c>).
/// </summary>
internal static class BabelCldrTables
{
    /// <summary>Gets every locale data file by its exact name (<c>root</c> included), with its own <c>latn</c> symbols.</summary>
    internal static IReadOnlyDictionary<string, (string? Group, string? Decimal)> LocaleFiles { get; } =
        BabelCldrData.LocaleFiles.ToDictionary(file => file.Name, file => (file.Group, file.Decimal), StringComparer.Ordinal);

    /// <summary>Gets the locale data files by name with case ignored, as a case-insensitive file system finds them.</summary>
    internal static IReadOnlyDictionary<string, string> LocaleFileNamesIgnoringCase { get; } =
        BabelCldrData.LocaleFiles.ToDictionary(file => file.Name, file => file.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets <c>get_global('parent_exceptions')</c>.</summary>
    internal static IReadOnlyDictionary<string, string> ParentExceptions { get; } = ReadPairs(BabelCldrData.ParentExceptions);

    /// <summary>Gets <c>get_global('language_aliases')</c>.</summary>
    internal static IReadOnlyDictionary<string, string> LanguageAliases { get; } = ReadPairs(BabelCldrData.LanguageAliases);

    /// <summary>Gets the first replacement of each <c>get_global('territory_aliases')</c> entry.</summary>
    internal static IReadOnlyDictionary<string, string> TerritoryAliases { get; } = ReadPairs(BabelCldrData.TerritoryAliases);

    /// <summary>Gets <c>get_global('script_aliases')</c>.</summary>
    internal static IReadOnlyDictionary<string, string> ScriptAliases { get; } = ReadPairs(BabelCldrData.ScriptAliases);

    /// <summary>Gets <c>get_global('variant_aliases')</c>.</summary>
    internal static IReadOnlyDictionary<string, string> VariantAliases { get; } = ReadPairs(BabelCldrData.VariantAliases);

    /// <summary>Gets <c>get_global('likely_subtags')</c>.</summary>
    internal static IReadOnlyDictionary<string, string> LikelySubtags { get; } = ReadPairs(BabelCldrData.LikelySubtags);

    /// <summary>
    /// Reads lines of <c>key&gt;value</c> pairs separated by spaces, in order, a later key replacing an earlier one
    /// as a Python dict does.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> ReadPairs(IEnumerable<string> table)
    {
        Dictionary<string, string> pairs = new(StringComparer.Ordinal);
        foreach (string entry in table.SelectMany(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
        {
            (string key, string value) = BabelLocaleIdentifier.Partition(entry, '>');
            pairs[key] = value;
        }

        return pairs;
    }
}
