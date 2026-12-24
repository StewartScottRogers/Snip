using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// ripgrep's <c>-S</c>, <c>--smart-case</c> rule: case is ignored when the patterns hold at least one
/// literal and no uppercase literal. A <c>\x</c>, <c>\u</c> or <c>\U</c> escape is the literal it names;
/// other letter escapes such as <c>\S</c> or <c>\p{Lu}</c>, flag groups, group names, counted repetitions
/// and ASCII class names are not literals.
/// </summary>
internal static class SmartCase
{
    private const string MetaCharacters = ".^$|()*+?[]{}";

    /// <summary>Whether <c>-S</c> ignores case for <paramref name="patterns"/>.</summary>
    /// <param name="patterns">The patterns as given, each one valid.</param>
    /// <param name="fixedStrings">Whether the patterns are literals (<c>-F</c>).</param>
    public static bool IgnoresCase(IReadOnlyList<string> patterns, bool fixedStrings)
    {
        bool anyLiteral = false;
        foreach (string pattern in patterns)
        {
            (bool literal, bool uppercase) = fixedStrings ? (pattern.Length > 0, Enumerable.Range(0, pattern.Length).Any(index => CaseFolding.IsUppercaseAt(pattern, index))) : ScanRegex(pattern);
            if (uppercase)
            {
                return false;
            }

            anyLiteral |= literal;
        }

        return anyLiteral;
    }

    private static (bool AnyLiteral, bool AnyUppercase) ScanRegex(string pattern)
    {
        bool anyLiteral = false;
        bool anyUppercase = false;
        int index = 0;
        while (index < pattern.Length)
        {
            string? literal = ReadAt(pattern, ref index);
            anyLiteral |= literal is not null;
            anyUppercase |= literal is not null && CaseFolding.IsUppercaseAt(literal, 0);
        }

        return (anyLiteral, anyUppercase);
    }

    /// <summary>Reads the construct at <paramref name="index"/> and moves past it; returns the literal it is, or <see langword="null"/> when it is not one.</summary>
    private static string? ReadAt(string pattern, ref int index)
    {
        if (pattern[index] == '\\' && "xuU".Contains(CharAt(pattern, index + 1)))
        {
            return char.ConvertFromUtf32(RustEscapes.ReadCodePoint(pattern, ref index));
        }

        int next = SkipConstruct(pattern, index);
        string? literal = next == index ? pattern.Substring(index, char.IsSurrogatePair(pattern, index) ? 2 : 1) : null;
        index = Math.Max(next, index + (literal?.Length ?? 0));
        return literal;
    }

    /// <summary>The index after the construct at <paramref name="index"/> that is not a literal, or <paramref name="index"/> itself when it is a literal.</summary>
    private static int SkipConstruct(string pattern, int index)
    {
        char current = pattern[index];
        if (current == '\\')
        {
            return SkipEscape(pattern, index);
        }

        string? ends = ConstructEnds(current, CharAt(pattern, index + 1));
        if (ends is not null)
        {
            return SkipPast(pattern, index, ends);
        }

        return MetaCharacters.Contains(current) ? index + 1 : index;
    }

    /// <summary>The characters that end a flag group or group name, a counted repetition or an ASCII class name starting with <paramref name="current"/>, or <see langword="null"/> when none starts there.</summary>
    private static string? ConstructEnds(char current, char next) => (current, next) switch
    {
        ('(', '?') => ":)>",
        ('{', _) => "}",
        ('[', ':') => "]",
        _ => null,
    };

    /// <summary>
    /// Skips a letter escape such as <c>\w</c>, <c>\pL</c> or <c>\p{Lu}</c>. An escaped punctuation
    /// character such as <c>\.</c> is a literal: the backslash is counted as one and the character after it
    /// is skipped as a meta character or counted as a literal of its own.
    /// </summary>
    private static int SkipEscape(string pattern, int index)
    {
        char letter = CharAt(pattern, index + 1);
        if (!char.IsAsciiLetter(letter))
        {
            return index;
        }

        if (letter is not ('p' or 'P'))
        {
            return index + 2;
        }

        return CharAt(pattern, index + 2) == '{' ? SkipPast(pattern, index, "}") : Math.Min(pattern.Length, index + 3);
    }

    /// <summary>The character at <paramref name="index"/>, or NUL past the pattern's end.</summary>
    private static char CharAt(string pattern, int index) => index < pattern.Length ? pattern[index] : '\0';

    private static int SkipPast(string pattern, int index, string ends)
    {
        int end = pattern.IndexOfAny(ends.ToCharArray(), index + 1);
        return end < 0 ? pattern.Length : end + 1;
    }
}
