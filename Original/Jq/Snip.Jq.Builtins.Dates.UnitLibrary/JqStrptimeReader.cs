namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// What every platform's <c>strptime</c> does alike: match a format against text from left to right, blanks in the
/// format matching any run of blanks and other characters themselves, and read names in any case, whole or
/// abbreviated. Each platform's own class reads the conversions.
/// </summary>
/// <param name="input">The text to parse.</param>
internal abstract class JqStrptimeReader(string input)
{
    /// <summary>Gets the fields read, from jq's <c>struct tm</c>: 0, but 8 and 367 for the days no conversion set.</summary>
    protected JqBrokenDownTime Time { get; } = new() { WeekDay = 8, YearDay = 367 };

    /// <summary>Gets or sets the index of the next character of the text.</summary>
    protected int Position { get; set; }

    /// <summary>Gets the text not yet read.</summary>
    protected string Remainder => input[Position..];

    /// <summary>Gets a value indicating whether the text is read to its end or to a blank, as jq requires.</summary>
    protected bool EndsAtBlankOrEnd => Position == input.Length || IsBlank(input[Position]);

    /// <summary>Gets whether a character is one C's <c>isspace</c> accepts.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it is a blank.</returns>
    protected static bool IsBlank(char character) => character is ' ' or '\t' or '\n' or '\v' or '\f' or '\r';

    /// <summary>Matches the conversion after a <c>%</c>.</summary>
    /// <param name="format">The format.</param>
    /// <param name="index">The index after the <c>%</c>, moved past the conversion.</param>
    /// <returns>Whether the text matches.</returns>
    protected abstract bool MatchConversion(string format, ref int index);

    /// <summary>Matches a format from the current position.</summary>
    /// <param name="format">The format.</param>
    /// <returns>Whether the text matches.</returns>
    protected bool Match(string format)
    {
        int index = 0;
        while (index < format.Length)
        {
            char character = format[index++];
            bool matched = character switch
            {
                '%' => MatchConversion(format, ref index),
                _ when IsBlank(character) => SkipBlanks(),
                _ => MatchCharacter(character),
            };
            if (!matched)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets a character of the text without reading it, or NUL past the end.</summary>
    /// <param name="offset">How far past the current position.</param>
    /// <returns>The character.</returns>
    protected char Peek(int offset = 0) => Position + offset < input.Length ? input[Position + offset] : '\0';

    /// <summary>Reads the current character, which must be a digit.</summary>
    /// <returns>Its value.</returns>
    protected int ReadDigit() => input[Position++] - '0';

    /// <summary>Reads a character if it is the one expected.</summary>
    /// <param name="expected">The character.</param>
    /// <returns>Whether it was.</returns>
    protected bool MatchCharacter(char expected)
    {
        if (Position < input.Length && input[Position] == expected)
        {
            Position++;
            return true;
        }

        return false;
    }

    /// <summary>Skips any blanks.</summary>
    /// <returns>Always <see langword="true"/>, so that it can stand as a conversion.</returns>
    protected bool SkipBlanks()
    {
        while (IsBlank(Peek()))
        {
            Position++;
        }

        return true;
    }

    /// <summary>Reads one or more digits of any number.</summary>
    /// <returns>Whether there was one.</returns>
    protected bool SkipDigits()
    {
        int start = Position;
        while (char.IsAsciiDigit(Peek()))
        {
            Position++;
        }

        return Position > start;
    }

    /// <summary>Reads everything up to a blank or the end.</summary>
    /// <returns>Always <see langword="true"/>, so that it can stand as a conversion.</returns>
    protected bool SkipToBlank()
    {
        while (!EndsAtBlankOrEnd)
        {
            Position++;
        }

        return true;
    }

    /// <summary>Reads a word in any case.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether the text goes on with it.</returns>
    protected bool MatchWord(string word)
    {
        if (Position + word.Length > input.Length || string.Compare(input, Position, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) != 0)
        {
            return false;
        }

        Position += word.Length;
        return true;
    }

    /// <summary>Reads one of a list of names, whole or abbreviated.</summary>
    /// <param name="names">The names.</param>
    /// <returns>The name's index, or -1.</returns>
    protected int ReadName(string[] names)
    {
        for (int index = 0; index < names.Length; index++)
        {
            if (MatchWord(names[index]) || MatchWord(names[index][..JqEnglishNames.AbbreviationLength]))
            {
                return index;
            }
        }

        return -1;
    }
}
