using System.Globalization;
using System.Text;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What a character is to <c>\X</c>.</summary>
internal enum Pcre2GraphemeKind
{
    /// <summary>A character with none of the other kinds.</summary>
    Other,

    /// <summary>A carriage return.</summary>
    CarriageReturn,

    /// <summary>A line feed.</summary>
    LineFeed,

    /// <summary>A control character, which is a cluster alone.</summary>
    Control,

    /// <summary>A character that extends what is before it.</summary>
    Extend,

    /// <summary>A spacing mark, which extends too, but not inside an emoji sequence.</summary>
    SpacingMark,

    /// <summary>The zero width joiner.</summary>
    ZeroWidthJoiner,

    /// <summary>A character that joins what follows it.</summary>
    Prepend,

    /// <summary>A Hangul leading consonant.</summary>
    HangulLeading,

    /// <summary>A Hangul vowel.</summary>
    HangulVowel,

    /// <summary>A Hangul trailing consonant.</summary>
    HangulTrailing,

    /// <summary>A Hangul syllable without a trailing consonant.</summary>
    HangulSyllable,

    /// <summary>A Hangul syllable with a trailing consonant.</summary>
    HangulClosedSyllable,

    /// <summary>A regional indicator, two of which make a flag.</summary>
    RegionalIndicator,

    /// <summary>An extended pictographic character, such as an emoji.</summary>
    Pictographic,
}

/// <summary>
/// Where the clusters of <c>\X</c> end, as rg 16.0.0 was measured to end them (ADR-0562). They are not .NET's text elements: any number of regional
/// indicators are one cluster, only another follows one, and a prepending character does not take an emoji. What kind a character is comes from .NET,
/// by where its text elements end, which was compared with rg for every character.
/// </summary>
internal static class Pcre2GraphemeClusters
{
    private const string Mark = "\u0300";
    private const string Vowel = "\u1161";
    private const string Trailing = "\u11A8";
    private const string Emoji = "\U0001F600";
    private const string EmojiAndJoiner = "\U0001F600\u200D";
    private const string JoinerAndEmoji = "\u200D\U0001F600";

    // The kind of each character up to U+FFFF once it is asked for, one more than its number; 0 until then.
    private static readonly byte[] Known = new byte[char.MaxValue + 1];

    /// <summary>The kind of a character.</summary>
    /// <param name="codePoint">A character, not half a surrogate pair.</param>
    public static Pcre2GraphemeKind KindOf(int codePoint)
    {
        if (codePoint > char.MaxValue)
        {
            return Find(codePoint);
        }

        if (Known[codePoint] == 0)
        {
            Known[codePoint] = (byte)((int)Find(codePoint) + 1);
        }

        return (Pcre2GraphemeKind)(Known[codePoint] - 1);
    }

    /// <summary>Whether no cluster ends between two characters of a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">Where the second character starts.</param>
    /// <param name="start">Where the cluster started, or an earlier cluster; nothing before it is looked at.</param>
    public static bool Joins(string text, int index, int start)
    {
        int before = Previous(text, index, start);
        Pcre2GraphemeKind first = KindOf(CodePointAt(text, before));
        Pcre2GraphemeKind second = KindOf(CodePointAt(text, index));
        return first is Pcre2GraphemeKind.ZeroWidthJoiner && second is Pcre2GraphemeKind.Pictographic
            ? FollowsPictographic(text, before, start)
            : Joins(first, second);
    }

    /// <summary>Where the character before a place starts.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">A place after <paramref name="start"/>.</param>
    /// <param name="start">A place before which nothing is looked at.</param>
    public static int Previous(string text, int index, int start) =>
        index - 2 >= start && char.IsSurrogatePair(text[index - 2], text[index - 1]) ? index - 2 : index - 1;

    // Half a surrogate pair, which no text read from bytes holds, is taken as any character.
    private static int CodePointAt(string text, int index) => Rune.TryGetRuneAt(text, index, out Rune rune) ? rune.Value : Rune.ReplacementChar.Value;

    /// <summary>Whether a pictographic character stands before a joiner, with only extending characters between them.</summary>
    private static bool FollowsPictographic(string text, int joiner, int start)
    {
        for (int index = joiner; index > start;)
        {
            index = Previous(text, index, start);
            Pcre2GraphemeKind kind = KindOf(CodePointAt(text, index));
            if (kind != Pcre2GraphemeKind.Extend)
            {
                return kind == Pcre2GraphemeKind.Pictographic;
            }
        }

        return false;
    }

    private static bool Joins(Pcre2GraphemeKind first, Pcre2GraphemeKind second) => first switch
    {
        Pcre2GraphemeKind.CarriageReturn => second == Pcre2GraphemeKind.LineFeed,
        Pcre2GraphemeKind.LineFeed or Pcre2GraphemeKind.Control => false,
        Pcre2GraphemeKind.RegionalIndicator => second == Pcre2GraphemeKind.RegionalIndicator,
        _ => IsExtending(second) || JoinsBase(first, second),
    };

    private static bool IsExtending(Pcre2GraphemeKind kind) =>
        kind is Pcre2GraphemeKind.Extend or Pcre2GraphemeKind.SpacingMark or Pcre2GraphemeKind.ZeroWidthJoiner;

    private static bool JoinsBase(Pcre2GraphemeKind first, Pcre2GraphemeKind second) => first switch
    {
        Pcre2GraphemeKind.Prepend => second is not (Pcre2GraphemeKind.Pictographic or Pcre2GraphemeKind.CarriageReturn
            or Pcre2GraphemeKind.LineFeed or Pcre2GraphemeKind.Control),
        _ => JoinsHangul(first, second),
    };

    private static bool JoinsHangul(Pcre2GraphemeKind first, Pcre2GraphemeKind second) => first switch
    {
        Pcre2GraphemeKind.HangulLeading => second is Pcre2GraphemeKind.HangulLeading or Pcre2GraphemeKind.HangulVowel
            or Pcre2GraphemeKind.HangulSyllable or Pcre2GraphemeKind.HangulClosedSyllable,
        Pcre2GraphemeKind.HangulSyllable or Pcre2GraphemeKind.HangulVowel => second is Pcre2GraphemeKind.HangulVowel or Pcre2GraphemeKind.HangulTrailing,
        Pcre2GraphemeKind.HangulClosedSyllable or Pcre2GraphemeKind.HangulTrailing => second == Pcre2GraphemeKind.HangulTrailing,
        _ => false,
    };

    private static Pcre2GraphemeKind Find(int codePoint) => codePoint switch
    {
        '\r' => Pcre2GraphemeKind.CarriageReturn,
        '\n' => Pcre2GraphemeKind.LineFeed,
        0x200D => Pcre2GraphemeKind.ZeroWidthJoiner,
        >= 0x1F1E6 and <= 0x1F1FF => Pcre2GraphemeKind.RegionalIndicator,
        _ => FindByTextElements(char.ConvertFromUtf32(codePoint)),
    };

    private static Pcre2GraphemeKind FindByTextElements(string character)
    {
        if (!IsOneElement(character + Mark))
        {
            return Pcre2GraphemeKind.Control;
        }

        if (IsOneElement("a" + character))
        {
            return IsOneElement(Emoji + character + JoinerAndEmoji) ? Pcre2GraphemeKind.Extend : Pcre2GraphemeKind.SpacingMark;
        }

        return IsOneElement(character + "a") ? Pcre2GraphemeKind.Prepend : FindHangulOrPictographic(character);
    }

    private static Pcre2GraphemeKind FindHangulOrPictographic(string character)
    {
        bool takesVowel = IsOneElement(character + Vowel);
        if (IsOneElement(character + Trailing))
        {
            return FindHangulBeforeTrailing(character, takesVowel);
        }

        if (takesVowel)
        {
            return Pcre2GraphemeKind.HangulLeading;
        }

        return IsOneElement(EmojiAndJoiner + character) ? Pcre2GraphemeKind.Pictographic : Pcre2GraphemeKind.Other;
    }

    /// <summary>The kind of a Hangul character that a trailing consonant joins.</summary>
    private static Pcre2GraphemeKind FindHangulBeforeTrailing(string character, bool takesVowel)
    {
        bool followsVowel = IsOneElement(Vowel + character);
        if (takesVowel)
        {
            return followsVowel ? Pcre2GraphemeKind.HangulVowel : Pcre2GraphemeKind.HangulSyllable;
        }

        return followsVowel ? Pcre2GraphemeKind.HangulTrailing : Pcre2GraphemeKind.HangulClosedSyllable;
    }

    private static bool IsOneElement(string text) => StringInfo.GetNextTextElementLength(text) == text.Length;
}
