namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>
/// The <c>(language, territory, script, variant, modifier)</c> tuple Babel 2.19.0's <c>parse_locale</c> returns
/// and <c>get_locale_identifier</c> joins (<c>babel/core.py</c>); a missing part is <see langword="null"/>.
/// </summary>
/// <param name="Language">The language code, such as <c>de</c>.</param>
/// <param name="Territory">The territory code, such as <c>DE</c> or <c>150</c>.</param>
/// <param name="Script">The script code, such as <c>Hant</c>.</param>
/// <param name="Variant">The variant code, such as <c>POSIX</c>.</param>
/// <param name="Modifier">The modifier after <c>@</c>, such as <c>euro</c>.</param>
public sealed record BabelLocaleParts(string Language, string? Territory, string? Script, string? Variant, string? Modifier)
{
    /// <summary>
    /// Ports <c>get_locale_identifier(tup, sep='_')</c> (core.py, lines 1384-1410): the non-empty parts of
    /// <c>(lang, script, territory, variant)</c> joined with <c>_</c>, then <c>@modifier</c> if there is one.
    /// </summary>
    /// <returns>The identifier, such as <c>zh_Hant_TW</c> or <c>de_AT@euro</c>.</returns>
    public override string ToString()
    {
        string joined = string.Join('_', new[] { Language, Script, Territory, Variant }.Where(part => !string.IsNullOrEmpty(part)));
        return string.IsNullOrEmpty(Modifier) ? joined : $"{joined}@{Modifier}";
    }
}
