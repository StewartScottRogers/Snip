using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Csvgrep;

/// <summary>Escapes, character classes and inline flags: CPython 3.14's <c>_escape</c>, <c>_class_escape</c> and <c>_parse_flags</c>.</summary>
internal sealed partial class PythonRegexTranslation
{
    private const string FlagLetters = "aiLmsux";

    /// <summary>Python's <c>\w</c> on <c>str</c> (<c>str.isalnum()</c> or <c>_</c>), as class members.</summary>
    private const string UnicodeWord = @"\p{L}\p{Nd}\p{Nl}\p{No}_";

    /// <summary>Python's <c>\s</c> on <c>str</c> (<c>str.isspace()</c>), as class members.</summary>
    private const string UnicodeSpace = @"\s\x1c-\x1f";

    private const string AsciiWord = "0-9A-Za-z_";

    private const string AsciiSpace = @"\t-\r ";

    /// <summary>An escape outside a character class.</summary>
    private void TranslateEscape()
    {
        int start = position;
        if (position + 1 >= pattern.Length)
        {
            throw Error("bad escape (end of pattern)", start);
        }

        char code = pattern[position + 1];
        position += 2;
        if (TryAppendCategory(code))
        {
            return;
        }

        if (char.IsAsciiDigit(code))
        {
            AppendNumericEscape(start, code);
            return;
        }

        AppendAtom(CodePointLiteral(ReadLiteralEscape(start, code), insideClass: false));
    }

    private bool TryAppendCategory(char code)
    {
        int anchor = "AZzbB".IndexOf(code, StringComparison.Ordinal);
        if (anchor >= 0)
        {
            AppendAnchor(anchor < 3 ? (anchor == 0 ? @"\A" : @"\z") : WordBoundary(code == 'b'));
            return true;
        }

        if (!"dDsSwW".Contains(code, StringComparison.Ordinal))
        {
            return false;
        }

        AppendAtom("[" + (char.IsUpper(code) ? "^" : string.Empty) + CategoryMembers(char.ToLowerInvariant(code)) + "]");
        return true;
    }

    private string CategoryMembers(char lower) => lower switch
    {
        'd' => ascii ? "0-9" : @"\d",
        's' => ascii ? AsciiSpace : UnicodeSpace,
        _ => ascii ? AsciiWord : UnicodeWord,
    };

    /// <summary>A category inside a class; the negated ones are complements under ASCII, .NET's own otherwise.</summary>
    private string CategoryInsideClass(char code)
    {
        int negated = "DSW".IndexOf(code, StringComparison.Ordinal);
        if (negated < 0)
        {
            return CategoryMembers(code);
        }

        return ascii ? AsciiComplements[negated] : @"\" + code;
    }

    /// <summary>The ASCII <c>\D</c>, <c>\S</c> and <c>\W</c> as class members: the complements of <c>[0-9]</c>, <c>[\t-\r ]</c> and <c>[0-9A-Za-z_]</c>.</summary>
    private static readonly string[] AsciiComplements =
    [
        @"\u0000-\u002F\u003A-\uFFFF",
        @"\u0000-\u0008\u000E-\u001F\u0021-\uFFFF",
        @"\u0000-\u002F\u003A-\u0040\u005B-\u005E\u0060\u007B-\uFFFF",
    ];

    private string WordBoundary(bool boundary)
    {
        string word = "[" + CategoryMembers('w') + "]";
        return boundary
            ? $"(?:(?<={word})(?!{word})|(?<!{word})(?={word}))"
            : $"(?:(?<={word})(?={word})|(?<!{word})(?!{word}))";
    }

    /// <summary><c>\0</c> and octal escapes, or a numbered back reference to a closed group.</summary>
    private void AppendNumericEscape(int start, char first)
    {
        if (first == '0')
        {
            ReadOctalDigits(2);
            AppendAtom(CodePointLiteral(OctalValue(start), insideClass: false));
            return;
        }

        if (ReadsThreeOctalDigits(first))
        {
            AppendAtom(CodePointLiteral(OctalValue(start), insideClass: false));
            return;
        }

        AppendNumberedReference(start);
    }

    /// <summary>Reads a second digit, and a third when all three are octal: an octal escape rather than a group number.</summary>
    private bool ReadsThreeOctalDigits(char first)
    {
        if (!NextIs(char.IsAsciiDigit))
        {
            return false;
        }

        position++;
        if (!IsOctal(first) || !IsOctal(pattern[position - 1]) || !NextIs(IsOctal))
        {
            return false;
        }

        position++;
        return true;
    }

    private bool NextIs(Func<char, bool> test) => position < pattern.Length && test(pattern[position]);

    private void AppendNumberedReference(int start)
    {
        int group = int.Parse(pattern[(start + 1)..position], CultureInfo.InvariantCulture);
        if (group > groupCount)
        {
            throw Error($"invalid group reference {group}", start + 1);
        }

        if (openGroups.Contains(group))
        {
            throw Error("cannot refer to an open group", start);
        }

        AppendAtom($@"\k<{group}>");
    }

    private static bool IsOctal(char character) => character is >= '0' and <= '7';

    private void ReadOctalDigits(int count)
    {
        for (int read = 0; read < count && position < pattern.Length && IsOctal(pattern[position]); read++)
        {
            position++;
        }
    }

    private int OctalValue(int start)
    {
        int value = Convert.ToInt32(pattern[(start + 1)..position], 8);
        return value > 255
            ? throw Error($"octal escape value {pattern[start..position]} outside of range 0-0o377", start)
            : value;
    }

    /// <summary>The code point of an escape that stands for one character, or CPython's error for a bad one.</summary>
    private int ReadLiteralEscape(int start, char code)
    {
        int simple = "afnrtv".IndexOf(code, StringComparison.Ordinal);
        if (simple >= 0)
        {
            return "\a\f\n\r\t\v"[simple];
        }

        int hex = "xuU".IndexOf(code, StringComparison.Ordinal);
        if (hex >= 0)
        {
            return ReadHexEscape(start, 2 << hex);
        }

        if (code == 'N')
        {
            throw Error(@"snip does not read \N{...} character names yet", start);
        }

        return char.IsAsciiLetter(code) ? throw Error($@"bad escape \{code}", start) : ReadEscapedCodePoint(code);
    }

    private int ReadEscapedCodePoint(char code)
    {
        if (char.IsHighSurrogate(code) && position < pattern.Length && char.IsLowSurrogate(pattern[position]))
        {
            position++;
            return char.ConvertToUtf32(code, pattern[position - 1]);
        }

        return code;
    }

    private int ReadHexEscape(int start, int count)
    {
        int digitsStart = position;
        while (position < pattern.Length && position - digitsStart < count && char.IsAsciiHexDigit(pattern[position]))
        {
            position++;
        }

        string digits = pattern[digitsStart..position];
        if (digits.Length != count)
        {
            throw Error($"incomplete escape {pattern[start..position]}", start);
        }

        long value = long.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        return value > 0x10FFFF ? throw Error($"bad escape {pattern[start..position]}", start) : (int)value;
    }

    /// <summary>A code point as a .NET literal; an astral one is its surrogate pair, grouped outside a class.</summary>
    private static string CodePointLiteral(int codePoint, bool insideClass)
    {
        if (codePoint <= 0xFFFF)
        {
            return $@"\u{codePoint:X4}";
        }

        string pair = char.ConvertFromUtf32(codePoint);
        string escaped = $@"\u{(int)pair[0]:X4}\u{(int)pair[1]:X4}";
        return insideClass ? escaped : $"(?:{escaped})";
    }

    /// <summary>A character class: a <c>]</c> first is literal, ranges need two single characters in order.</summary>
    private void TranslateClass()
    {
        int start = position;
        position++;
        StringBuilder members = new();
        bool negate = Peek('^');
        position += negate ? 1 : 0;
        RequireClassCharacter(start);
        bool closed = ReadClassMember(start, members);
        while (!closed)
        {
            closed = ReadClassMemberOrEnd(start, members);
        }

        AppendAtom("[" + (negate ? "^" : string.Empty) + members.ToString() + "]");
    }

    private void RequireClassCharacter(int start)
    {
        if (position >= pattern.Length)
        {
            throw Error("unterminated character set", start);
        }
    }

    /// <summary>Reads the closing <c>]</c> or one more item; returns whether the class closed.</summary>
    private bool ReadClassMemberOrEnd(int start, StringBuilder members)
    {
        RequireClassCharacter(start);
        if (pattern[position] == ']')
        {
            position++;
            return true;
        }

        return ReadClassMember(start, members);
    }

    /// <summary>Reads one item or range into <paramref name="members"/>; returns whether a trailing <c>-]</c> closed the class.</summary>
    private bool ReadClassMember(int start, StringBuilder members)
    {
        ClassItem low = ReadClassItem();
        if (!Peek('-'))
        {
            members.Append(low.Text);
            return false;
        }

        position++;
        RequireClassCharacter(start);
        if (pattern[position] == ']')
        {
            position++;
            members.Append(low.Text).Append(@"\-");
            return true;
        }

        members.Append(ReadRange(low));
        return false;
    }

    private string ReadRange(ClassItem low)
    {
        ClassItem high = ReadClassItem();
        if (low.CodePoint is not int lowPoint || high.CodePoint is not int highPoint || highPoint < lowPoint)
        {
            throw Error($"bad character range {low.Token}-{high.Token}", position - low.Token.Length - 1 - high.Token.Length);
        }

        return low.Text + "-" + high.Text;
    }

    private ClassItem ReadClassItem()
    {
        if (pattern[position] != '\\')
        {
            string token = pattern[position].ToString();
            position++;
            int codePoint = ReadEscapedCodePoint(token[0]);
            return new ClassItem(CodePointLiteral(codePoint, insideClass: true), codePoint, token);
        }

        return ReadClassEscape();
    }

    private ClassItem ReadClassEscape()
    {
        int start = position;
        if (position + 1 >= pattern.Length)
        {
            throw Error("bad escape (end of pattern)", start);
        }

        char code = pattern[position + 1];
        string token = pattern.Substring(start, 2);
        position += 2;
        if ("dDsSwW".Contains(code, StringComparison.Ordinal))
        {
            return new ClassItem(CategoryInsideClass(code), null, token);
        }

        int codePoint = ReadClassCodePoint(start, code);
        return new ClassItem(CodePointLiteral(codePoint, insideClass: true), codePoint, token);
    }

    private int ReadClassCodePoint(int start, char code)
    {
        if (code == 'b')
        {
            return '\b';
        }

        if (IsOctal(code))
        {
            ReadOctalDigits(2);
            return OctalValue(start);
        }

        return char.IsAsciiDigit(code) ? throw Error($@"bad escape \{code}", start) : ReadLiteralEscape(start, code);
    }

    /// <summary><c>(?aiLmsux)</c> at the start, or a scoped <c>(?flags-flags:...)</c>.</summary>
    private void OpenFlags(int start, char first)
    {
        if (first != '-' && !FlagLetters.Contains(first, StringComparison.Ordinal))
        {
            throw Error("unknown extension ?" + first, start + 1);
        }

        string added = first == '-' ? string.Empty : ReadAddedFlags();
        char terminator = pattern[position];
        position++;
        if (terminator == ')')
        {
            ApplyGlobalFlags(start, added);
            return;
        }

        OpenScopedFlags(start, added, terminator == '-' ? ReadRemovedFlags() : string.Empty);
    }

    private void OpenScopedFlags(int start, string added, string removed)
    {
        if (added.Any(flag => removed.Contains(flag, StringComparison.Ordinal)))
        {
            throw Error("bad inline flags: flag turned on and off", position - 1);
        }

        string off = DotNetFlags(removed);
        PushFrame(start, "(?" + DotNetFlags(added) + (off.Length > 0 ? "-" + off : string.Empty) + ":", null);
        ApplyScopedFlags(added, removed);
    }

    /// <summary>Sets the verbose and ASCII flags inside a scoped flags group.</summary>
    private void ApplyScopedFlags(string added, string removed)
    {
        verbose = Has(added, 'x') || (verbose && !Has(removed, 'x'));
        ascii = Has(added, 'a') || (ascii && !Has(added, 'u'));
    }

    private static bool Has(string flags, char flag) => flags.Contains(flag, StringComparison.Ordinal);

    private string ReadAddedFlags()
    {
        StringBuilder added = new();
        while (true)
        {
            char flag = pattern[position];
            position++;
            CheckAddedFlag(flag, added.ToString());
            added.Append(flag);
            char next = NextFlagCharacter("missing -, : or )");
            if (Has(")-:", next))
            {
                return added.ToString();
            }

            RequireFlag(next, "missing -, : or )");
        }
    }

    private void CheckAddedFlag(char flag, string added)
    {
        if (flag == 'L')
        {
            throw Error("bad inline flags: cannot use 'L' flag with a str pattern", position);
        }

        if ((flag == 'a' && added.Contains('u', StringComparison.Ordinal)) || (flag == 'u' && added.Contains('a', StringComparison.Ordinal)))
        {
            throw Error("bad inline flags: flags 'a', 'u' and 'L' are incompatible", position);
        }
    }

    private string ReadRemovedFlags()
    {
        StringBuilder removed = new();
        string missing = "missing flag";
        while (true)
        {
            char flag = NextFlagCharacter(missing);
            if (removed.Length > 0 && flag == ':')
            {
                position++;
                return removed.ToString();
            }

            RequireFlag(flag, missing);
            position++;
            if (Has("auL", flag))
            {
                throw Error("bad inline flags: cannot turn off flags 'a', 'u' and 'L'", position);
            }

            removed.Append(flag);
            missing = "missing :";
        }
    }

    private char NextFlagCharacter(string missing) =>
        position < pattern.Length ? pattern[position] : throw Error(missing, position);

    /// <summary>CPython's error for a character that is not a flag letter: <c>unknown flag</c> for a letter, else <paramref name="otherwise"/>.</summary>
    private void RequireFlag(char character, string otherwise)
    {
        if (!Has(FlagLetters, character))
        {
            throw Error(char.IsLetter(character) ? "unknown flag" : otherwise, position);
        }
    }

    private void ApplyGlobalFlags(int start, string added)
    {
        if (!atStart)
        {
            throw Error("global flags not at the start of the expression", start);
        }

        verbose |= added.Contains('x', StringComparison.Ordinal);
        ascii |= added.Contains('a', StringComparison.Ordinal);
        string flags = DotNetFlags(added);
        if (flags.Length > 0)
        {
            output.Append("(?").Append(flags).Append(')');
        }
    }

    /// <summary>The flags .NET reads itself: <c>i</c>, <c>m</c> and <c>s</c>; <c>a</c>, <c>u</c> and <c>x</c> are applied by the translation.</summary>
    private static string DotNetFlags(string flags) => new([.. flags.Where(flag => "ims".Contains(flag, StringComparison.Ordinal))]);

    /// <summary>One character class item.</summary>
    /// <param name="Text">Its .NET class members.</param>
    /// <param name="CodePoint">The code point of a single character; <see langword="null"/> for a category.</param>
    /// <param name="Token">CPython's token for it in a range error: the character, or the backslash and the next one.</param>
    private sealed record ClassItem(string Text, int? CodePoint, string Token);
}
