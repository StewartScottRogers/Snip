using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Translates what follows a backslash in an Oniguruma pattern (Perl_NG syntax, as jq compiles it) into .NET. A
/// backslash before a letter Oniguruma gives no meaning (<c>\h</c>, <c>\v</c>, <c>\u</c>, <c>\g</c>) stands for
/// the letter itself, as in the pinned jq.
/// </summary>
internal sealed class JqPatternEscapes
{
    private const string Anchors = "bBAzZG";
    private const string PassThrough = "wWsSdDtnrfae";
    private const string Unsupported = "KyY";
    private const string OctalDigits = "01234567";

    private static readonly Dictionary<char, string> Shorthands = new()
    {
        ['R'] = @"(?:\r\n|[\n\v\f\r\u0085\u2028\u2029])",
        ['N'] = @"[^\n]",
        ['O'] = @"[\s\S]",
        ['X'] = @"(?>\r\n|\P{M}\p{M}*)",
    };

    private readonly JqPatternReader reader;
    private readonly JqPatternWriter writer;
    private readonly Dictionary<char, Func<char, bool>> specials;
    private readonly Dictionary<char, Func<char, string?>> inClass;

    /// <summary>Initializes a new instance of the <see cref="JqPatternEscapes"/> class.</summary>
    /// <param name="reader">The pattern being read.</param>
    /// <param name="writer">The .NET pattern being written.</param>
    public JqPatternEscapes(JqPatternReader reader, JqPatternWriter writer)
    {
        this.reader = reader;
        this.writer = writer;
        specials = Specials();
        inClass = InClass();
    }

    private Dictionary<char, Func<char, bool>> Specials()
    {
        Dictionary<char, Func<char, bool>> specials = new()
        {
            ['x'] = _ => Write(TryHexadecimal(out int value) ? CodePoint(value) : "x"),
            ['0'] = first => Write(CodePoint(Octal(first))),
            ['k'] = _ => NameReference(),
            ['p'] = _ => Property(false),
            ['P'] = _ => Property(true),
            ['Q'] = _ => Quote(),
            ['c'] = _ => Control(),
        };
        foreach (char digit in "123456789")
        {
            specials[digit] = Backreference;
        }

        foreach ((char letter, string text) in Shorthands)
        {
            specials[letter] = _ => Write(text);
        }

        return specials;
    }

    private Dictionary<char, Func<char, string?>> InClass()
    {
        Dictionary<char, Func<char, string?>> inClass = new()
        {
            ['x'] = _ => TryHexadecimal(out int value) ? ClassCodePoint(value) : "x",
            ['p'] = _ => ClassProperty(false),
            ['P'] = _ => ClassProperty(true),
            ['b'] = _ => "\\b",
        };
        foreach (char digit in OctalDigits)
        {
            inClass[digit] = first => ClassCodePoint(Octal(first));
        }

        foreach (char letter in PassThrough)
        {
            inClass[letter] = escaped => "\\" + escaped;
        }

        return inClass;
    }

    /// <summary>Gets .NET text for one character taken literally, in or out of a class.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The text.</returns>
    public static string Literal(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character == '_' || !char.IsAscii(character)
            ? character.ToString()
            : "\\" + character;
    }

    /// <summary>Translates an escape outside a character class, the backslash already read.</summary>
    public void Translate()
    {
        if (reader.AtEnd)
        {
            writer.Atom("\\");
            return;
        }

        char escaped = reader.Next();
        if (!(specials.TryGetValue(escaped, out Func<char, bool>? translate) && translate(escaped)))
        {
            TranslateOrdinary(escaped);
        }
    }

    /// <summary>Translates an escape inside a character class, the backslash already read.</summary>
    /// <returns>The .NET class text.</returns>
    public string TranslateInClass()
    {
        char escaped = reader.AtEnd ? throw JqRegexFailure.Of("end pattern at escape") : reader.Next();
        string? text = inClass.TryGetValue(escaped, out Func<char, string?>? translate) ? translate(escaped) : null;
        return text ?? Literal(escaped);
    }

    private static bool IsScalar(int value) => value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF);

    private static string CodePoint(int value) => !IsScalar(value) ? "(?!)" : value > 0xFFFF ? $"(?:{CodeUnits(value)})" : CodeUnits(value);

    private static string ClassCodePoint(int value) => IsScalar(value) ? CodeUnits(value) : string.Empty;

    private static string CodeUnits(int value) => string.Concat(char.ConvertFromUtf32(value).Select(unit => $@"\u{(int)unit:X4}"));

    private static bool IsNumber(string text) => text.Length > 0 && text.All(JqCharacterTests.Digit);

    private static Evaluator.Engine.JqError InvalidName(string name) => JqRegexFailure.Of($"invalid group name <{name}>");

    private bool Write(string text)
    {
        writer.Atom(text);
        return true;
    }

    private void TranslateOrdinary(char escaped)
    {
        if (Unsupported.Contains(escaped, StringComparison.Ordinal))
        {
            throw JqRegexFailure.Of($"snip does not support \\{escaped}");
        }

        if (Anchors.Contains(escaped, StringComparison.Ordinal))
        {
            writer.Anchor("\\" + escaped);
            return;
        }

        writer.Atom(PassThrough.Contains(escaped, StringComparison.Ordinal) ? "\\" + escaped : Literal(escaped));
    }

    private bool TryHexadecimal(out int value)
    {
        if (reader.Peek() != '{')
        {
            string pair = reader.TakeWhile(JqCharacterTests.HexDigit, 2);
            value = pair.Length == 0 ? 0 : int.Parse(pair, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return true;
        }

        return TryBracedHexadecimal(out value);
    }

    private bool TryBracedHexadecimal(out int value)
    {
        string digits = reader.PeekWhile(JqCharacterTests.HexDigit, 1);
        value = 0;
        if (digits.Length == 0 || reader.Peek(1 + digits.Length) != '}')
        {
            return false;
        }

        reader.Skip(digits.Length + 2);
        value = digits.Length > 8 ? throw JqRegexFailure.Of("too long wide-char value") : int.Parse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return true;
    }

    private int Octal(char first)
    {
        string digits = first + reader.TakeWhile(digit => OctalDigits.Contains(digit, StringComparison.Ordinal), 2);
        return Convert.ToInt32(digits, 8);
    }

    private bool Backreference(char first)
    {
        string run = first + reader.PeekWhile(JqCharacterTests.Digit, 0, 2);
        bool octal = run.Length > 1 && OctalDigits.Contains(first, StringComparison.Ordinal) && int.Parse(run, CultureInfo.InvariantCulture) > writer.GroupNames.Count;
        if (octal)
        {
            return Write(CodePoint(Octal(first)));
        }

        reader.Skip(run.Length - 1);
        writer.Atom($"(?:\\{run})", mayBeEmpty: true);
        return true;
    }

    private bool NameReference()
    {
        char opener = reader.Peek();
        if (!"<'".Contains(opener, StringComparison.Ordinal))
        {
            return false;
        }

        reader.Next();
        ReferenceGroup(reader.TryTakeUntil(opener == '<' ? '>' : '\'', out string text) ? text : throw InvalidName(text));
        return true;
    }

    private void ReferenceGroup(string name)
    {
        if (IsNumber(name))
        {
            writer.Atom($"(?:\\k<{int.Parse(name, CultureInfo.InvariantCulture)}>)");
            return;
        }

        writer.NameReference(JqPatternGroups.IsValidName(name) ? name : throw InvalidName(name));
    }

    private bool Property(bool negated)
    {
        return reader.TryTake('{') && Write(JqPatternProperties.Outside(PropertyName(), negated));
    }

    private string? ClassProperty(bool negated)
    {
        return reader.TryTake('{') ? JqPatternProperties.Inside(PropertyName(), negated) : null;
    }

    private string PropertyName()
    {
        return reader.TryTakeUntil('}', out string name) ? name : throw JqRegexFailure.Of("end pattern with unmatched parenthesis");
    }

    private bool Quote()
    {
        System.Text.StringBuilder quoted = new();
        while (!reader.AtEnd && !(reader.Peek() == '\\' && reader.Peek(1) == 'E'))
        {
            quoted.Append(reader.Next());
        }

        reader.Skip(2);
        foreach (char character in quoted.ToString())
        {
            writer.Atom(Regex.Escape(character.ToString()));
        }

        return true;
    }

    private bool Control()
    {
        return Write(reader.AtEnd ? throw JqRegexFailure.Of("end pattern at control") : "\\c" + reader.Next());
    }
}
