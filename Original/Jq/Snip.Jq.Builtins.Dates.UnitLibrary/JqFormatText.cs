namespace Snip.Jq.Builtins.Dates;

/// <summary>Reads the flags, width and modifier of a <c>strftime</c> or <c>strptime</c> conversion.</summary>
internal static class JqFormatText
{
    /// <summary>The digits of a width.</summary>
    public const string Digits = "0123456789";

    /// <summary>The modifiers that ask for a locale's alternative forms.</summary>
    public const string Modifiers = "EO";

    /// <summary>Gets the part of a string C's functions read, which ends at the first NUL.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The part before the NUL, or the whole string.</returns>
    public static string UpToNul(string text) => text.Split('\0', 2)[0];

    /// <summary>Gets a character of a format, or NUL past its end.</summary>
    /// <param name="format">The format.</param>
    /// <param name="index">The index.</param>
    /// <returns>The character.</returns>
    public static char CharacterAt(string format, int index) => index < format.Length ? format[index] : '\0';

    /// <summary>Gets whether a character is one of a few.</summary>
    /// <param name="characters">The few.</param>
    /// <param name="character">The character.</param>
    /// <returns>Whether it is.</returns>
    public static bool Has(string characters, char character) => characters.Contains(character, StringComparison.Ordinal);

    /// <summary>Reads the next character of a format if it is one of a few.</summary>
    /// <param name="format">The format.</param>
    /// <param name="index">The index, moved past the character when it is read.</param>
    /// <param name="characters">The few.</param>
    /// <returns>The character, or NUL when it is none of them.</returns>
    public static char ReadOneOf(string format, ref int index, string characters)
    {
        char character = CharacterAt(format, index);
        if (!Has(characters, character))
        {
            return '\0';
        }

        index++;
        return character;
    }

    /// <summary>Skips a run of a few characters.</summary>
    /// <param name="format">The format.</param>
    /// <param name="index">Where the run may start.</param>
    /// <param name="characters">The few.</param>
    /// <returns>The index after the run.</returns>
    public static int SkipAny(string format, int index, string characters)
    {
        while (Has(characters, CharacterAt(format, index)))
        {
            index++;
        }

        return index;
    }
}
