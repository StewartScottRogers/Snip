using Snip.Csvkit.Agate.Types.Locales;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// The number symbols agate's <c>Number</c> takes from Babel 2.19.0 (<c>number.py</c>, lines 38-52):
/// <c>Locale.parse(locale).number_symbols.get('latn', ...)</c>'s group and decimal symbols, from CLDR 49 (ADR-0162).
/// </summary>
public static class AgateNumberLocale
{
    /// <summary>The locale <c>Number</c> uses by default (<c>locale='en_US'</c>).</summary>
    public const string Default = "en_US";

    /// <summary>
    /// Gets the <c>latn</c> group and decimal symbols of <paramref name="locale"/>: <c>Locale.parse(locale)</c>,
    /// then its <c>number_symbols</c>.
    /// </summary>
    /// <param name="locale">The locale, such as <c>en_US</c> or <c>de_DE</c>.</param>
    /// <returns>The symbols, such as <c>.</c> and <c>,</c> for <c>de_DE</c>.</returns>
    /// <exception cref="Csv.PythonException"><c>ValueError</c> for a malformed locale.</exception>
    /// <exception cref="BabelUnknownLocaleException">Babel has no data for the locale.</exception>
    public static BabelNumberSymbols NumberSymbolsOf(string locale) => BabelLocale.Parse(locale).GetNumberSymbols();
}
