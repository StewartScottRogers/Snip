using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>
/// Babel 2.19.0's <c>babel/localedata.py</c> for the <c>latn</c> number symbols: <c>exists</c>,
/// <c>normalize_locale</c>, <c>resolve_locale_filename</c> and <c>load</c>, whose inheritance merges each
/// parent's data under the locale's own, from <c>root</c> down.
/// </summary>
public static class BabelLocaleData
{
    private static readonly HashSet<string> WindowsReservedNames = new(
        ["con", "prn", "aux", "nul", .. Enumerable.Range(0, 10).SelectMany(digit => new[] { $"com{digit}", $"lpt{digit}" })],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Ports <c>exists(name)</c> (localedata.py, lines 67-80): a data file named <c>name</c> exists, or
    /// <c>normalize_locale</c> finds the name among the locale identifiers with case ignored.
    /// </summary>
    /// <param name="name">The locale identifier, such as <c>de_DE</c>.</param>
    /// <param name="directory">How the platform treats the data directory.</param>
    /// <returns>Whether Babel has data for the name.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a name Windows reserves.</exception>
    public static bool Exists(string name, BabelLocaleDataDirectory directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        return name.Length > 0 && (FindFile(name, directory) is not null || NormalizeLocale(name) is not null);
    }

    /// <summary>
    /// Ports <c>normalize_locale(name)</c> (localedata.py, lines 30-42): the locale identifier (<c>root</c> left
    /// out) equal to the stripped, lowered name with case ignored.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The identifier, or <see langword="null"/> for <c>None</c>.</returns>
    public static string? NormalizeLocale(string name)
    {
        string normalized = PythonStrings.Lower(PythonStrings.Strip(name));
        return BabelCldrTables.LocaleFiles.Keys.FirstOrDefault(
            identifier => identifier != "root" && PythonStrings.Lower(identifier) == normalized);
    }

    /// <summary>
    /// Ports <c>Locale(...).number_symbols</c> through <c>load(name)</c> (localedata.py, lines 112-160): the
    /// <c>latn</c> group and decimal symbols of the named data file, merged over its parent's, which
    /// <c>parent_exceptions</c> names, or <c>root</c> for a script the language is not likely written in, or the
    /// name without its last <c>_</c> part.
    /// </summary>
    /// <param name="name">The data identifier, such as <c>de_DE</c>.</param>
    /// <param name="directory">How the platform treats the data directory.</param>
    /// <returns>The group and decimal symbols.</returns>
    /// <exception cref="PythonException"><c>FileNotFoundError</c> when a data file in the chain is missing.</exception>
    public static BabelNumberSymbols LoadNumberSymbols(string name, BabelLocaleDataDirectory directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        (string? group, string? @decimal) = Load(Basename(name, directory.IsWindows), directory);
        return new BabelNumberSymbols(group!, @decimal!);
    }

    /// <summary>
    /// Ports <c>_is_non_likely_script(name)</c> (localedata.py, lines 94-110): the name is <c>lang_Script</c> alone
    /// and the script is not the one <c>likely_subtags[lang]</c> gives.
    /// </summary>
    /// <param name="name">The data identifier.</param>
    /// <returns>Whether the locale inherits from <c>root</c> (CLDR's <c>nonlikelyScript</c> rule).</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when the language has no likely subtags.</exception>
    public static bool IsNonLikelyScript(string name)
    {
        BabelLocaleParts parts;
        try
        {
            parts = BabelLocaleIdentifier.ParseLocale(name);
        }
        catch (PythonException error) when (error.TypeName == "ValueError")
        {
            return false;
        }

        if (parts is not { Script: not null, Territory: null, Variant: null, Modifier: null })
        {
            return false;
        }

        string? likelySubtag = BabelCldrTables.LikelySubtags.GetValueOrDefault(parts.Language);
        return parts.Script != BabelLocaleIdentifier.ParseLocale(likelySubtag).Script;
    }

    /// <summary>
    /// Ports <c>os.path.basename</c> as <c>resolve_locale_filename</c> and <c>load</c> apply it: the text after the
    /// last <c>/</c>, or on Windows (<c>ntpath</c>) after a drive and the last <c>/</c> or <c>\</c>.
    /// </summary>
    internal static string Basename(string name, bool isWindows)
    {
        if (!isWindows)
        {
            return name[(name.LastIndexOf('/') + 1)..];
        }

        string path = name.Length >= 2 && name[1] == ':' ? name[2..] : name;
        return path[(path.LastIndexOfAny(['/', '\\']) + 1)..];
    }

    /// <summary>Ports <c>os.path.splitext(name)[0]</c> for a name without a directory: the name before its last dot, unless only dots precede it.</summary>
    internal static string StemOf(string fileName)
    {
        int dot = fileName.LastIndexOf('.');
        return dot > 0 && fileName[..dot].Any(character => character != '.') ? fileName[..dot] : fileName;
    }

    /// <summary>
    /// Ports <c>resolve_locale_filename(name)</c> (localedata.py, lines 45-58) and <c>os.path.exists</c> of the file
    /// it names: the data file's exact name, or <see langword="null"/> when there is none.
    /// </summary>
    private static string? FindFile(string name, BabelLocaleDataDirectory directory)
    {
        string fileName = Basename(name, directory.IsWindows);
        if (directory.IsWindows && IsWindowsReservedName(StemOf(fileName)))
        {
            throw new PythonException("ValueError", $"Name {fileName} is invalid on Windows");
        }

        if (directory.IgnoresCase)
        {
            return BabelCldrTables.LocaleFileNamesIgnoringCase.GetValueOrDefault(fileName);
        }

        return BabelCldrTables.LocaleFiles.ContainsKey(fileName) ? fileName : null;
    }

    private static (string? Group, string? Decimal) Load(string name, BabelLocaleDataDirectory directory)
    {
        if (name == "root")
        {
            return ReadOwnSymbols(name, directory);
        }

        (string? Group, string? Decimal) inherited = Load(ParentOf(name), directory);
        (string? group, string? @decimal) = ReadOwnSymbols(name, directory);
        return (group ?? inherited.Group, @decimal ?? inherited.Decimal);
    }

    /// <summary>Lines 140-147: <c>parent_exceptions</c>, else <c>root</c> for a non-likely script, else the name without its last part.</summary>
    private static string ParentOf(string name)
    {
        string? parent = BabelCldrTables.ParentExceptions.GetValueOrDefault(name);
        if (!string.IsNullOrEmpty(parent))
        {
            return parent;
        }

        if (IsNonLikelyScript(name))
        {
            return "root";
        }

        int lastSeparator = name.LastIndexOf('_');
        return lastSeparator < 0 ? "root" : name[..lastSeparator];
    }

    /// <summary>Lines 149-154: opens the data file, which a missing file fails as <c>open</c> does.</summary>
    private static (string? Group, string? Decimal) ReadOwnSymbols(string name, BabelLocaleDataDirectory directory)
    {
        string fileName = FindFile(name, directory)
            ?? throw new PythonException("FileNotFoundError", $"[Errno 2] No such file or directory: {PythonText.Repr($"babel/locale-data/{name}.dat")}");
        return BabelCldrTables.LocaleFiles[fileName];
    }

    /// <summary>
    /// Ports <c>_windows_reserved_name_re.match(stem)</c>, <c>^(con|prn|aux|nul|com[0-9]|lpt[0-9])$</c> with
    /// <c>re.I</c>, whose <c>$</c> also matches before a final newline.
    /// </summary>
    internal static bool IsWindowsReservedName(string stem)
    {
        string name = stem.EndsWith('\n') ? stem[..^1] : stem;
        return WindowsReservedNames.Contains(name);
    }
}
