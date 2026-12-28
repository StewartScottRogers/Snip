namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The locale jq's <c>setlocale(LC_ALL, "")</c> writes and reads dates in. Only jq's macOS build answers differently for
/// it, and only for the date of <c>%x</c> in <c>en_US.UTF-8</c> (ADR-0211).
/// </summary>
public static class JqTimeLocale
{
    /// <summary>Gets the locale <c>LC_TIME</c> is in: the first of the three variables that is set and not empty.</summary>
    /// <param name="lcAll">The value of <c>LC_ALL</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="lcTime">The value of <c>LC_TIME</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="lang">The value of <c>LANG</c>, or <see langword="null"/> when it is not set.</param>
    /// <returns>The locale's name, or <see langword="null"/> for the C locale when none is set.</returns>
    public static string? FromVariables(string? lcAll, string? lcTime, string? lang) =>
        Array.Find([lcAll, lcTime, lang], value => !string.IsNullOrEmpty(value));

    /// <summary>Gets the format Apple's C library writes and reads <c>%x</c> as.</summary>
    /// <param name="locale">The locale's name, or <see langword="null"/> for the C locale.</param>
    /// <returns>The format with a four-digit year in <c>en_US.UTF-8</c>, and the C locale's otherwise.</returns>
    internal static string AppleDateFormat(string? locale) => locale == "en_US.UTF-8" ? "%m/%d/%Y" : "%m/%d/%y";
}
