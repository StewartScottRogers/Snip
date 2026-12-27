namespace Snip.Jq.Builtins.Dates;

/// <summary>Reads the pieces of a <c>TZ</c> string from left to right. The text is untrusted: numbers stop growing at a limit.</summary>
/// <param name="text">The text.</param>
internal sealed class JqZoneTextScanner(string text)
{
    /// <summary>The largest number read; a longer one counts as this.</summary>
    private const int LargestNumber = 1_000_000;

    private int position;

    /// <summary>Gets a value indicating whether all of the text was read.</summary>
    public bool IsAtEnd => position == text.Length;

    /// <summary>Gets the next character, or NUL at the end.</summary>
    public char Next => IsAtEnd ? '\0' : text[position];

    /// <summary>Gets a value indicating whether what is left is one comma.</summary>
    public bool IsLoneComma => position == text.Length - 1 && text[position] == ',';

    /// <summary>Reads a character, when it is the next.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it was.</returns>
    public bool TryRead(char character)
    {
        if (IsAtEnd || text[position] != character)
        {
            return false;
        }

        position++;
        return true;
    }

    /// <summary>Reads a sign, when one is next.</summary>
    /// <returns>Whether it was a minus sign.</returns>
    public bool ReadMinusSign()
    {
        bool isMinus = TryRead('-');
        if (!isMinus)
        {
            TryRead('+');
        }

        return isMinus;
    }

    /// <summary>Reads the number after a colon.</summary>
    /// <returns>The number, 0 without a colon, or <see langword="null"/> for a colon without digits.</returns>
    public int? ReadAfterColon() => TryRead(':') ? ReadNumber() : 0;

    /// <summary>Reads the characters that pass a test.</summary>
    /// <param name="belongs">The test.</param>
    /// <returns>The characters, maybe none.</returns>
    public string ReadWhile(Func<char, bool> belongs)
    {
        int start = position;
        while (!IsAtEnd && belongs(text[position]))
        {
            position++;
        }

        return text[start..position];
    }

    /// <summary>Reads the digits of a number.</summary>
    /// <returns>The number, or <see langword="null"/> when no digit is next.</returns>
    public int? ReadNumber()
    {
        string digits = ReadWhile(char.IsAsciiDigit);
        return digits.Length == 0 ? null : digits.Aggregate(0, (number, digit) => Math.Min((number * 10) + (digit - '0'), LargestNumber));
    }
}
