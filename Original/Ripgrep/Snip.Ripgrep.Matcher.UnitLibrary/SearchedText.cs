using System.Text;
using System.Text.Unicode;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Text as the matcher reads it. Bytes that are not UTF-8 are in it as U+FFFF, and only <see cref="HasInvalidBytes"/> tells them from a
/// U+FFFF that is there in UTF-8. No pattern matches them, unless it is one of bytes, as with <c>--no-unicode</c> (ADR-0352).
/// </summary>
/// <param name="Characters">The text.</param>
/// <param name="HasInvalidBytes">Whether a U+FFFF in it stands for bytes that are not UTF-8.</param>
public readonly record struct SearchedText(string Characters, bool HasInvalidBytes)
{
    /// <summary>What stands for the bytes of one broken character. No text holds it: Unicode keeps it for uses such as this.</summary>
    internal const char InvalidBytes = '\uFFFF';

    private readonly SpecialCharacters special = OtherWordCharacters.LookIn(Characters);

    /// <summary>
    /// <see cref="Characters"/> with the stray bytes marked that a word boundary reads past (<see cref="StrayContinuationBytes"/>); null when it has none.
    /// </summary>
    internal string? CharactersWithStraysMarked { get; private init; }

    /// <summary>Whether it holds characters past U+FFFF, which are two characters each in it.</summary>
    internal bool HasSupplementary => (special & SpecialCharacters.Supplementary) != 0;

    /// <summary>
    /// Whether it holds a character of words that .NET takes for none (<see cref="OtherWordCharacters"/>), so that <c>\w</c> and <c>\b</c> must be written otherwise.
    /// </summary>
    internal bool HasOtherWordCharacters => (special & SpecialCharacters.OtherWord) != 0;

    private static readonly Encoding MarkingUtf8 = Encoding.GetEncoding(
        Encoding.UTF8.CodePage, EncoderFallback.ReplacementFallback, new DecoderReplacementFallback(InvalidBytes.ToString()));

    /// <summary>Text without invalid bytes.</summary>
    /// <param name="characters">The text.</param>
    public static implicit operator SearchedText(string characters) => FromString(characters);

    /// <summary>Text without invalid bytes.</summary>
    /// <param name="characters">The text.</param>
    public static SearchedText FromString(string characters)
    {
        ArgumentNullException.ThrowIfNull(characters);
        return new SearchedText(characters, HasInvalidBytes: false);
    }

    /// <summary>A part of the text.</summary>
    /// <param name="start">Where the part starts.</param>
    /// <param name="end">Where it ends.</param>
    public SearchedText Slice(int start, int end) =>
        new(Characters[start..end], HasInvalidBytes) { CharactersWithStraysMarked = CharactersWithStraysMarked?[start..end] };

    /// <summary>Decodes UTF-8. Bytes that are not UTF-8 become as many characters as .NET, and <see cref="Rune"/>, make of them.</summary>
    /// <param name="bytes">The bytes.</param>
    public static SearchedText Decode(ReadOnlySpan<byte> bytes)
    {
        string characters = MarkingUtf8.GetString(bytes);
        bool hasInvalidBytes = characters.Contains(InvalidBytes, StringComparison.Ordinal) && !Utf8.IsValid(bytes);
        return new SearchedText(characters, hasInvalidBytes)
        {
            CharactersWithStraysMarked = hasInvalidBytes ? StrayContinuationBytes.Mark(bytes, characters) : null,
        };
    }
}
