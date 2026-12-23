// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using System.Globalization;
using System.Text;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>Reads a scalar in single or double quotes.</summary>
internal static class YamlQuotedScalarScanner
{
    // Each escape that stands for one fixed character: the letters, then their characters at the same places.
    private const string EscapeLetters = "0abt\tnvfre \"'\\N_LP";
    private const string EscapedCharacters = "\0\a\b\t\t\n\v\f\r\u001b \"'\\\u0085\u00a0\u2028\u2029";

    /// <summary>Reads the scalar whose opening quote is here.</summary>
    public static YamlToken Scan(YamlCharacterInput input)
    {
        byte quote = input[0];
        YamlMark start = input.Mark;
        YamlTextBuilder text = new();
        YamlFoldedSpace space = new(input);
        input.Skip();
        while (true)
        {
            input.Require(4);
            CheckNotCutOff(input, start);
            if (ReadWord(input, quote, text, start))
            {
                space.StartAfterEscapedBreak();
            }

            input.Require(1);
            if (input[0] == quote)
            {
                break;
            }

            space.Take(0, start);
            space.FoldInto(text);
        }

        input.Skip();
        return new YamlToken(YamlTokenKind.Scalar, start)
        {
            Value = text.ToString(),
            Style = quote == '\'' ? YamlScalarStyle.SingleQuoted : YamlScalarStyle.DoubleQuoted,
        };
    }

    private static void CheckNotCutOff(YamlCharacterInput input, YamlMark start)
    {
        if (input.IsAtDocumentMarker())
        {
            throw YamlException.FromScanner(start, input.Mark, "found unexpected document indicator");
        }

        if (input.IsEnd(0))
        {
            throw YamlException.FromScanner(start, input.Mark, "found unexpected end of stream");
        }
    }

    /// <summary>Reads up to a blank, a line break or the closing quote; true when a backslash ended the line.</summary>
    private static bool ReadWord(YamlCharacterInput input, byte quote, YamlTextBuilder text, YamlMark start)
    {
        while (!input.IsBlankBreakOrEnd(0))
        {
            if (quote == '"' && input[0] == '\\')
            {
                if (input.IsBreak(1))
                {
                    input.Require(3);
                    input.Skip();
                    input.SkipBreak();
                    return true;
                }

                ReadEscape(input, text, start);
            }
            else if (!ReadUnescaped(input, quote, text))
            {
                return false;
            }

            input.Require(2);
        }

        return false;
    }

    /// <summary>Reads one character, or two single quotes that stand for one; false at the closing quote.</summary>
    private static bool ReadUnescaped(YamlCharacterInput input, byte quote, YamlTextBuilder text)
    {
        if (input[0] == quote)
        {
            if (quote == '"' || input[1] != quote)
            {
                return false;
            }

            input.Skip();
        }

        input.ReadInto(text);
        return true;
    }

    private static void ReadEscape(YamlCharacterInput input, YamlTextBuilder text, YamlMark start)
    {
        char letter = (char)input[1];
        int fixedCharacter = EscapeLetters.IndexOf(letter, StringComparison.Ordinal);
        int digits = DigitsAfter(letter);
        if (digits == 0 && fixedCharacter < 0)
        {
            throw YamlException.FromScanner(start, input.Mark, "found unknown escape character");
        }

        input.Skip(2);
        AppendRune(text, digits == 0 ? new Rune(EscapedCharacters[fixedCharacter]) : ReadCodePoint(input, digits, start));
    }

    private static int DigitsAfter(char letter) => letter switch
    {
        'x' => 2,
        'u' => 4,
        'U' => 8,
        _ => 0,
    };

    private static Rune ReadCodePoint(YamlCharacterInput input, int digits, YamlMark start)
    {
        input.Require(digits);
        Span<char> code = stackalloc char[digits];
        for (int digit = 0; digit < digits; digit++)
        {
            code[digit] = char.IsAsciiHexDigit((char)input[digit])
                ? (char)input[digit]
                : throw YamlException.FromScanner(start, input.Mark, "did not find expected hexdecimal number");
        }

        if (!Rune.TryCreate(uint.Parse(code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture), out Rune character))
        {
            throw YamlException.FromScanner(start, input.Mark, "found invalid Unicode character escape code");
        }

        input.Skip(digits);
        return character;
    }

    private static void AppendRune(YamlTextBuilder text, Rune character)
    {
        Span<byte> bytes = stackalloc byte[4];
        text.Append(bytes[..character.EncodeToUtf8(bytes)]);
    }
}
