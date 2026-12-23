namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>The character classes of mlr's YAML library (<c>yamlprivateh.go</c> of <c>go.yaml.in/yaml/v3</c> 3.0.6, MIT licence).</summary>
internal static class YamlCharacters
{
    /// <summary>The byte order mark, which the library always escapes.</summary>
    public const char ByteOrderMark = '\ufeff';

    private const string Breaks = "\n\r\u0085\u2028\u2029";

    /// <summary>Tells whether YAML ends a line at a character: CR, LF, NEL, LS or PS.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a line break.</returns>
    public static bool IsBreak(char character) => Breaks.Contains(character, StringComparison.Ordinal);

    /// <summary>Tells whether the library writes a character without an escape; it never does so above U+FFFF, so a surrogate is not printable.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for LF, U+0020 to U+007E, U+00A0 to U+D7FF and U+E000 to U+FFFD, but not U+FEFF.</returns>
    public static bool IsPrintable(char character) =>
        character == '\n' || char.IsBetween(character, ' ', '~') || (char.IsBetween(character, '\u00a0', '\ufffd') && !char.IsSurrogate(character) && character != ByteOrderMark);
}
