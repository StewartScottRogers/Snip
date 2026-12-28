namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>How the machine reads its text: by whole characters.</summary>
internal sealed partial class Pcre2Machine
{
    /// <summary>The code unit at a place.</summary>
    /// <param name="index">The place.</param>
    public char CharacterAt(int index) => text[index];

    /// <summary>Whether some characters stand at a place, before the end.</summary>
    /// <param name="index">The place.</param>
    /// <param name="characters">The characters.</param>
    public bool IsAt(int index, string characters) => text.AsSpan(index, End - index).StartsWith(characters, StringComparison.Ordinal);

    /// <summary>The character at a place, and how many code units it takes.</summary>
    /// <param name="index">The place.</param>
    /// <param name="length">1, or 2 for a character past U+FFFF.</param>
    public int CodePointAt(int index, out int length)
    {
        bool isPair = char.IsHighSurrogate(text[index]) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]);
        length = isPair ? 2 : 1;
        return isPair ? char.ConvertToUtf32(text[index], text[index + 1]) : text[index];
    }

    /// <summary>The character that is next, unless the text ends here.</summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="length">How many code units it takes.</param>
    public bool TryRead(out int codePoint, out int length)
    {
        (codePoint, length) = (0, 0);
        if (Position >= End)
        {
            return false;
        }

        codePoint = CodePointAt(Position, out length);
        return true;
    }

    /// <summary>Whether a class holds a character of this text.</summary>
    /// <param name="characters">The class.</param>
    /// <param name="codePoint">The character.</param>
    public bool Holds(CharacterClass characters, int codePoint) =>
        characters.Set.Contains(codePoint) && !(hasInvalidBytes && codePoint == SearchedText.InvalidBytes);

    /// <summary>Takes the next character if a class holds it.</summary>
    /// <param name="characters">The class.</param>
    /// <returns>Whether it did.</returns>
    public bool Take(CharacterClass characters)
    {
        if (!TryRead(out int codePoint, out int length) || !Holds(characters, codePoint))
        {
            return false;
        }

        Position += length;
        return true;
    }

    /// <summary>The place of the character before a place.</summary>
    /// <param name="index">A place after the start of the text.</param>
    public int Previous(int index) =>
        index - 2 >= TextStart && char.IsSurrogatePair(text[index - 2], text[index - 1]) ? index - 2 : index - 1;
}
