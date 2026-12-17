namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// The number symbols agate's <c>Number</c> takes from Babel's <c>Locale.parse(locale).number_symbols</c>
/// (the <c>latn</c> system), for the locales ported so far: <c>en_US</c>, whose group symbol is
/// <c>,</c> and decimal symbol <c>.</c>. Other locales are BL-208's and extend this file.
/// </summary>
public static class AgateNumberLocale
{
    /// <summary>The locale <c>Number</c> uses by default (<c>locale='en_US'</c>).</summary>
    public const string Default = "en_US";

    /// <summary>Gets the group symbol of <paramref name="locale"/> (<c>number_symbols['group']</c>).</summary>
    /// <param name="locale">The locale, such as <c>en_US</c>.</param>
    /// <returns>The group symbol.</returns>
    /// <exception cref="NotSupportedException">The locale is not ported yet.</exception>
    public static string GroupSymbolOf(string locale)
    {
        RequirePorted(locale);
        return ",";
    }

    /// <summary>Gets the decimal symbol of <paramref name="locale"/> (<c>number_symbols['decimal']</c>).</summary>
    /// <param name="locale">The locale, such as <c>en_US</c>.</param>
    /// <returns>The decimal symbol.</returns>
    /// <exception cref="NotSupportedException">The locale is not ported yet.</exception>
    public static string DecimalSymbolOf(string locale)
    {
        RequirePorted(locale);
        return ".";
    }

    private static void RequirePorted(string locale)
    {
        if (locale != Default)
        {
            throw new NotSupportedException($"The number symbols of locale '{locale}' are not ported yet (BL-208).");
        }
    }
}
