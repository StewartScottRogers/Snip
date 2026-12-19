using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>
/// Babel 2.19.0's <c>Locale</c> (<c>babel/core.py</c>) as agate's <c>Number</c> uses it: <c>Locale.parse</c>, then
/// <c>number_symbols</c> of the data file the locale was found under.
/// </summary>
public sealed class BabelLocale
{
    private const string EmptyIdentifierAdvice =
        "\n\nIf you didn't explicitly pass an empty value to a Babel function, "
        + "this could be caused by there being no suitable locale environment variables for the API you tried to use.";

    private readonly BabelLocaleDataDirectory directory;

    private BabelLocale(BabelLocaleParts parts, string dataIdentifier, BabelLocaleDataDirectory directory)
    {
        Parts = parts;
        DataIdentifier = dataIdentifier;
        this.directory = directory;
    }

    /// <summary>Gets the locale's language, territory, script, variant and modifier.</summary>
    public BabelLocaleParts Parts { get; }

    /// <summary>Gets the name of the data file the locale reads (<c>self.__data_identifier</c>).</summary>
    public string DataIdentifier { get; }

    /// <summary>
    /// Ports <c>Locale.parse(identifier)</c> (core.py, lines 294-458) with the default <c>sep='_'</c> and
    /// <c>resolve_likely_subtags=True</c>, against the running platform's data directory.
    /// </summary>
    /// <param name="identifier">The identifier, such as <c>de_DE</c>.</param>
    /// <returns>The locale.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for an empty or malformed identifier.</exception>
    /// <exception cref="BabelUnknownLocaleException">No locale data exists for the identifier.</exception>
    public static BabelLocale Parse(string identifier) => Parse(identifier, BabelLocaleDataDirectory.Current);

    /// <summary>
    /// Ports <c>Locale.parse(identifier)</c>: <c>C</c> and <c>POSIX</c> read as <c>en_US_POSIX</c>; the parsed
    /// identifier is tried as it is, then through Babel's aliases and likely subtags.
    /// </summary>
    /// <param name="identifier">The identifier, such as <c>de_DE</c>.</param>
    /// <param name="directory">How the platform treats the data directory.</param>
    /// <returns>The locale.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for an empty or malformed identifier.</exception>
    /// <exception cref="BabelUnknownLocaleException">No locale data exists for the identifier.</exception>
    public static BabelLocale Parse(string identifier, BabelLocaleDataDirectory directory)
    {
        ArgumentNullException.ThrowIfNull(identifier);
        ArgumentNullException.ThrowIfNull(directory);
        if (identifier.Length == 0)
        {
            throw new PythonException("ValueError", $"Empty locale identifier value: {PythonText.Repr(identifier)}{EmptyIdentifierAdvice}");
        }

        BabelLocaleParts parts = BabelLocaleIdentifier.ParseLocale(PosixAsEnUsPosix(identifier));
        return TryLoad(parts, directory)
            ?? ResolveLikelySubtags(parts, directory)
            ?? throw new BabelUnknownLocaleException(parts.ToString());
    }

    /// <summary>Lines 380-383: <c>C</c> and <c>POSIX</c> (before any <c>.encoding</c>) are not CLDR languages; they read as <c>en_US_POSIX</c>.</summary>
    private static string PosixAsEnUsPosix(string identifier)
    {
        string posixStem = BabelLocaleIdentifier.Upper(BabelLocaleIdentifier.Partition(identifier, '.').Head);
        return posixStem == "C" || posixStem == "POSIX" ? "en_US_POSIX" : identifier;
    }

    /// <summary>Ports the <c>number_symbols</c> property (core.py, lines 690-705) for the <c>latn</c> system's group and decimal.</summary>
    /// <returns>The symbols.</returns>
    public BabelNumberSymbols GetNumberSymbols() => BabelLocaleData.LoadNumberSymbols(DataIdentifier, directory);

    /// <summary>Ports <c>Locale.__str__</c>: <c>get_locale_identifier</c> of the parts.</summary>
    /// <returns>The identifier, such as <c>de_DE</c>.</returns>
    public override string ToString() => Parts.ToString();

    /// <summary>
    /// Ports <c>_try_load(parts)</c>, <c>cls(*parts)</c> with <c>Locale.__init__</c> (core.py, lines 181-229): the
    /// data file is the identifier, else the identifier without its modifier; with neither, <see langword="null"/>.
    /// </summary>
    private static BabelLocale? TryLoad(BabelLocaleParts parts, BabelLocaleDataDirectory directory)
    {
        string identifier = parts.ToString();
        string withoutModifier = BabelLocaleIdentifier.Partition(identifier, '@').Head;
        if (BabelLocaleData.Exists(identifier, directory))
        {
            return new BabelLocale(parts, identifier, directory);
        }

        return BabelLocaleData.Exists(withoutModifier, directory) ? new BabelLocale(parts, withoutModifier, directory) : null;
    }

    /// <summary>Ports <c>_try_load_reducing(parts)</c>: the parts, then only the language and territory.</summary>
    private static BabelLocale? TryLoadReducing(BabelLocaleParts parts, BabelLocaleDataDirectory directory) =>
        TryLoad(parts, directory) ?? TryLoad(new BabelLocaleParts(parts.Language, parts.Territory, null, null, null), directory);

    /// <summary>
    /// Ports core.py lines 407-456: the parts through the language, territory, script and variant aliases
    /// (<c>ZZ</c> and <c>Zzzz</c> dropped), then the likely subtags of the whole identifier, then of the language
    /// with the territory kept.
    /// </summary>
    private static BabelLocale? ResolveLikelySubtags(BabelLocaleParts parts, BabelLocaleDataDirectory directory)
    {
        BabelLocaleParts aliased = ApplyAliases(parts);
        if (BabelCldrTables.LikelySubtags.TryGetValue(aliased.ToString(), out string? likelySubtag)
            && TryLoadReducing(BabelLocaleIdentifier.ParseLocale(likelySubtag), directory) is BabelLocale locale)
        {
            return locale;
        }

        if (!BabelCldrTables.LikelySubtags.TryGetValue(aliased.Language, out string? languageSubtag))
        {
            return null;
        }

        BabelLocaleParts likely = BabelLocaleIdentifier.ParseLocale(languageSubtag);
        return TryLoadReducing(likely with { Territory = aliased.Territory }, directory);
    }

    /// <summary>Lines 416-426: each part through its alias table; territory <c>ZZ</c> and script <c>Zzzz</c> become <c>None</c>.</summary>
    private static BabelLocaleParts ApplyAliases(BabelLocaleParts parts)
    {
        string? territory = Alias(BabelCldrTables.TerritoryAliases, parts.Territory);
        string? script = Alias(BabelCldrTables.ScriptAliases, parts.Script);
        return new BabelLocaleParts(
            BabelCldrTables.LanguageAliases.GetValueOrDefault(parts.Language, parts.Language),
            territory == "ZZ" ? null : territory,
            script == "Zzzz" ? null : script,
            Alias(BabelCldrTables.VariantAliases, parts.Variant),
            parts.Modifier);
    }

    /// <summary>Ports <c>aliases.get(code or '', code)</c>.</summary>
    private static string? Alias(IReadOnlyDictionary<string, string> aliases, string? code) =>
        code is not null && aliases.TryGetValue(code, out string? replacement) ? replacement : code;
}
