using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>A place in a pattern, and what is read there.</summary>
/// <param name="pattern">The whole pattern PCRE2 is given.</param>
internal sealed class Pcre2Cursor(string pattern)
{
    /// <summary>What is read past the end. A pattern can hold it too, so what matters there also looks at <see cref="IsAtEnd"/>.</summary>
    private const char None = '\0';

    /// <summary>The whole pattern.</summary>
    public string Pattern { get; } = pattern;

    /// <summary>Where the next character is.</summary>
    public int Index { get; set; }

    /// <summary>Whether nothing is left.</summary>
    public bool IsAtEnd => Index >= Pattern.Length;

    /// <summary>The next character.</summary>
    public char Current => Peek(0);

    /// <summary>The character some places on.</summary>
    /// <param name="ahead">How many places.</param>
    public char Peek(int ahead) => Index + ahead < Pattern.Length ? Pattern[Index + ahead] : None;

    /// <summary>Whether some text is next.</summary>
    /// <param name="text">The text.</param>
    public bool IsAt(string text) => string.CompareOrdinal(Pattern, Index, text, 0, text.Length) == 0;

    /// <summary>Reads a text if it is next.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether it was.</returns>
    public bool Take(string text)
    {
        bool isNext = IsAt(text);
        Index += isNext ? text.Length : 0;
        return isNext;
    }

    /// <summary>Reads characters for as long as they are of some kind.</summary>
    /// <param name="isOfKind">Whether a character is.</param>
    /// <param name="most">The most characters to read.</param>
    /// <returns>What was read.</returns>
    public string TakeWhile(Func<char, bool> isOfKind, int most = int.MaxValue)
    {
        int start = Index;
        while (!IsAtEnd && Index - start < most && isOfKind(Current))
        {
            Index++;
        }

        return Pattern[start..Index];
    }

    /// <summary>Reads one whole character. There must be one.</summary>
    public int TakeCodePoint()
    {
        int codePoint = CurrentRune.Value;
        Index += CurrentRune.Utf16SequenceLength;
        return codePoint;
    }

    /// <summary>The whole character that is next; U+FFFD at the end and for half a surrogate pair.</summary>
    public Rune CurrentRune => Rune.DecodeFromUtf16(Pattern.AsSpan(Math.Min(Index, Pattern.Length)), out Rune rune, out _) == OperationStatus.Done ? rune : Rune.ReplacementChar;

    /// <summary>Skips spaces and tabs.</summary>
    public void SkipBlanks() => TakeWhile(IsBlank);

    /// <summary>Whether a character is a space or a tab.</summary>
    /// <param name="character">The character.</param>
    public static bool IsBlank(char character) => character is ' ' or '\t';

    /// <summary>Refuses the pattern.</summary>
    /// <param name="index">Where the fault is.</param>
    /// <param name="reason">PCRE2's reason.</param>
    /// <exception cref="RipgrepPatternException">Always.</exception>
    [DoesNotReturn]
    public void Refuse(int index, string reason) => throw new Pcre2Fault(Pattern, index, reason).ToException();

    /// <summary>Refuses the pattern at the next character, unless something holds.</summary>
    /// <param name="holds">What must hold.</param>
    /// <param name="reason">PCRE2's reason if it does not.</param>
    /// <exception cref="RipgrepPatternException">It does not hold.</exception>
    public void Require([DoesNotReturnIf(false)] bool holds, string reason)
    {
        if (!holds)
        {
            Refuse(Index, reason);
        }
    }

    /// <summary>Refuses the pattern for something PCRE2 has and snip search does not.</summary>
    /// <param name="index">Where it is.</param>
    /// <param name="feature">What it is.</param>
    /// <exception cref="RipgrepPatternException">Always.</exception>
    [DoesNotReturn]
    public void RefuseUnsupported(int index, string feature) => throw Pcre2Fault.Unsupported(Pattern, index, feature).ToException();
}
