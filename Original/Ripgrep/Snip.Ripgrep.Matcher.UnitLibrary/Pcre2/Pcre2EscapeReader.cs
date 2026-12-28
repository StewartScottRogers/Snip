using System.Globalization;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads what a backslash starts.</summary>
/// <param name="cursor">Where the pattern is read.</param>
internal sealed class Pcre2EscapeReader(Pcre2Cursor cursor)
{
    private const int LastByte = 0xFF;
    private const int LastCodePoint = 0x10FFFF;
    private const string DigitsMissing = "digits missing after \\x or in \\x{} or \\o{} or \\N{U+}";
    private const string NotHexadecimal = "non-hex character in \\x{} (closing brace missing?)";

    /// <summary>PCRE2's reason for refusing escapes that Perl has and it has not.</summary>
    public const string NotSupported = "PCRE2 does not support \\F, \\L, \\l, \\N{name}, \\U, or \\u";

    // The letters that mean more than one character, or a place; what they mean is up to the reader of the pattern.
    private const string Others = "ABCEGKNQRXZbgkz";
    private const string InvalidInClass = "ABCGKRXZz";

    private static readonly Func<char, bool> IsHexadecimal = char.IsAsciiHexDigit;

    private static readonly Dictionary<char, int> Controls = new() { ['a'] = 7, ['e'] = 0x1B, ['f'] = 0xC, ['n'] = 0xA, ['r'] = 0xD, ['t'] = 9 };

    // The name of each escape's class, and which of the settings of (?a) holds it to ASCII.
    private static readonly Dictionary<char, (string Name, Pcre2AsciiClasses Held)> Classes = new()
    {
        ['d'] = ("digit", Pcre2AsciiClasses.Digits),
        ['h'] = ("blank", Pcre2AsciiClasses.None),
        ['s'] = ("space", Pcre2AsciiClasses.Space),
        ['v'] = ("vertical", Pcre2AsciiClasses.None),
        ['w'] = ("word", Pcre2AsciiClasses.Word),
    };

    /// <summary>Reads an escape outside a class. <c>\1</c> to <c>\9</c> and the letters with a meaning of their own are only passed over.</summary>
    /// <param name="flags">The settings.</param>
    public Pcre2Escape Read(Pcre2Flags flags)
    {
        char letter = TakeLetter();
        return letter is (>= '1' and <= '9') || (Others.Contains(letter) && !IsNamedCharacter(letter))
            ? new Pcre2Escape(letter, null, null)
            : ReadCommon(letter, flags);
    }

    /// <summary>Reads an escape in a class.</summary>
    /// <param name="flags">The settings.</param>
    public Pcre2Escape ReadInClass(Pcre2Flags flags)
    {
        char letter = TakeLetter();
        if (InvalidInClass.Contains(letter))
        {
            cursor.Refuse(cursor.Index - 1, "escape sequence is invalid in character class");
        }

        if (letter == 'N' && !IsNamedCharacter(letter))
        {
            cursor.Require(cursor.Current != '{', NotSupported);
            cursor.Refuse(cursor.Index, "\\N is not supported in a class");
        }

        return letter switch
        {
            'b' => new Pcre2Escape(letter, '\b', null),
            'g' or 'k' or '8' or '9' => new Pcre2Escape(letter, letter, null),
            _ => ReadCommon(letter, flags),
        };
    }

    /// <summary>Reads a character written as up to three octal digits.</summary>
    /// <param name="flags">The settings.</param>
    public int ReadOctal(Pcre2Flags flags)
    {
        int codePoint = Convert.ToInt32(cursor.TakeWhile(IsOctal, most: 3), 8);
        cursor.Require(flags.IsUnicode || codePoint <= LastByte, "octal value is greater than \\377 in 8-bit non-UTF-8 mode");
        return codePoint;
    }

    private static bool IsOctal(char character) => character is >= '0' and <= '7';

    private char TakeLetter()
    {
        cursor.Index++;
        cursor.Require(!cursor.IsAtEnd, "\\ at end of pattern");
        return cursor.Pattern[cursor.Index++];
    }

    /// <summary>Whether <c>\N</c> starts <c>\N{U+...}</c>.</summary>
    private bool IsNamedCharacter(char letter)
    {
        if (letter != 'N' || cursor.Current != '{')
        {
            return false;
        }

        int next = 1;
        while (Pcre2Cursor.IsBlank(cursor.Peek(next)))
        {
            next++;
        }

        return cursor.Peek(next) == 'U' && cursor.Peek(next + 1) == '+';
    }

    private Pcre2Escape ReadCommon(char letter, Pcre2Flags flags)
    {
        if (Controls.TryGetValue(letter, out int control))
        {
            return new Pcre2Escape(letter, control, null);
        }

        if ("pP".Contains(letter))
        {
            return ReadProperty(letter, flags);
        }

        if (Classes.TryGetValue(char.ToLowerInvariant(letter), out (string Name, Pcre2AsciiClasses Held) found) && char.IsAscii(letter))
        {
            CharacterClass named = Pcre2Characters.Named(found.Name, flags.IsUnicodeClass(found.Held))!;
            return new Pcre2Escape(letter, null, char.IsUpper(letter) ? named.Negate() : named);
        }

        return new Pcre2Escape(letter, ReadCharacter(letter, flags), null);
    }

    private Pcre2Escape ReadProperty(char letter, Pcre2Flags flags)
    {
        CharacterClass property = new Pcre2PropertyReader(cursor).Read(flags.IgnoresCase);
        return new Pcre2Escape(letter, null, letter == 'P' ? property.Negate() : property);
    }

    private int ReadCharacter(char letter, Pcre2Flags flags)
    {
        switch (letter)
        {
            case 'x':
                return ReadHexadecimal(flags);
            case 'o':
                cursor.Require(cursor.Take("{"), "missing opening brace after \\o");
                return ReadBraced(IsOctal, 8, "non-octal character in \\o{} (closing brace missing?)", flags);
            case 'N':
                return ReadNamedCharacter(flags);
            case 'c':
                return ReadControl();
            default:
                return ReadLiteral(letter, flags);
        }
    }

    private int ReadLiteral(char letter, Pcre2Flags flags)
    {
        if ("FLlUu".Contains(letter))
        {
            cursor.Refuse(cursor.Index, NotSupported);
        }

        cursor.Index--;
        if (IsOctal(letter))
        {
            return Known(ReadOctal(flags), flags);
        }

        cursor.Require(!char.IsAsciiLetter(letter), "unrecognized character follows \\");
        return cursor.TakeCodePoint();
    }

    private int ReadControl()
    {
        cursor.Require(cursor.Current is >= ' ' and <= '~', "\\c must be followed by a printable ASCII character");
        return char.ToUpperInvariant((char)cursor.TakeCodePoint()) ^ 0x40;
    }

    private int ReadNamedCharacter(Pcre2Flags flags)
    {
        cursor.Require(flags.IsUnicode, "\\N{U+dddd} is supported only in Unicode (UTF) mode");
        cursor.Index++;
        cursor.SkipBlanks();
        cursor.Index += 2;
        if (Pcre2Cursor.IsBlank(cursor.Current))
        {
            cursor.Refuse(cursor.Index + 1, NotHexadecimal);
        }

        return ReadBracedHexadecimal(flags);
    }

    private int ReadHexadecimal(Pcre2Flags flags) => cursor.Take("{") ? ReadBracedHexadecimal(flags) : Known(ReadShortHexadecimal(), flags);

    private int ReadShortHexadecimal()
    {
        string digits = cursor.TakeWhile(IsHexadecimal, most: 2);
        cursor.Require(digits.Length > 0, DigitsMissing);
        return int.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    }

    private int ReadBracedHexadecimal(Pcre2Flags flags) => ReadBraced(IsHexadecimal, 16, NotHexadecimal, flags);

    /// <summary>Reads digits and a closing brace, with spaces around the digits.</summary>
    private int ReadBraced(Func<char, bool> isDigit, int numberBase, string notADigit, Pcre2Flags flags)
    {
        cursor.SkipBlanks();
        cursor.Require(cursor.Current != '}', DigitsMissing);
        string digits = cursor.TakeWhile(isDigit).TrimStart('0');
        long codePoint = digits.Length > 8 ? long.MaxValue : Convert.ToInt64("0" + digits, numberBase);
        cursor.Require(codePoint <= (flags.IsUnicode ? LastCodePoint : LastByte), Pcre2Reasons.CodePointTooLarge);
        cursor.Require(codePoint is < 0xD800 or > 0xDFFF, "disallowed Unicode code point (>= 0xd800 && <= 0xdfff)");
        cursor.SkipBlanks();
        cursor.Require(cursor.Take("}"), notADigit);
        return Known((int)codePoint, flags);
    }

    /// <summary>With <c>--no-unicode</c> a number past ASCII is a byte, which a text of characters does not show.</summary>
    private int Known(int codePoint, Pcre2Flags flags)
    {
        if (!flags.IsUnicode && codePoint >= 0x80)
        {
            cursor.RefuseUnsupported(cursor.Index, "a byte past 7F with --no-unicode");
        }

        return codePoint;
    }
}
