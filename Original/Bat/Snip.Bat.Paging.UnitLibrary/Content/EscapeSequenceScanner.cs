using System.Buffers;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// Splits a line into plain text and ANSI/VT escape sequences as bat 0.27.0's
/// <c>EscapeSequenceOffsetsIterator</c> (src/vscreen.rs) does: CSI, OSC, nF, string-terminated DCS/SOS/PM/APC
/// and single-character <c>ESC</c> sequences, with the 8-bit C1 introducers U+0090, U+0098, U+009B, U+009D,
/// U+009E and U+009F read as their 7-bit forms.
/// </summary>
public static class EscapeSequenceScanner
{
    private const char Escape = '\u001B';
    private const char StringTerminator = '\u009C';

    private static readonly SearchValues<char> Introducers = SearchValues.Create("\u001B\u0090\u0098\u009B\u009D\u009E\u009F");
    private static readonly SearchValues<char> StringOpeners = SearchValues.Create("]PX^_");
    private static readonly SearchValues<char> StringEnds = SearchValues.Create("\u0007\u001B\u009C");

    /// <summary>
    /// Whether <paramref name="text"/> holds an escape sequence introducer.
    /// </summary>
    /// <param name="text">The text to search.</param>
    /// <returns><see langword="true"/> when an introducer is found.</returns>
    public static bool HasIntroducer(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return FindIntroducer(text, 0) < text.Length;
    }

    /// <summary>
    /// Splits <paramref name="text"/> into its stretches, in order.
    /// </summary>
    /// <param name="text">The line.</param>
    /// <returns>The stretches; a sequence cut short at the end of a line is a stretch of its own.</returns>
    public static IReadOnlyList<EscapeSequenceSegment> Scan(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<EscapeSequenceSegment> segments = [];
        int position = 0;
        while (position < text.Length)
        {
            if (IsIntroducer(text[position]))
            {
                (int end, int next) = ScanSequence(text, position);
                segments.Add(new EscapeSequenceSegment(position, end, false));
                position = next;
            }
            else
            {
                int end = FindIntroducer(text, position);
                segments.Add(new EscapeSequenceSegment(position, end, true));
                position = end;
            }
        }

        return segments;
    }

    private static bool IsIntroducer(char character)
    {
        return Introducers.Contains(character);
    }

    private static int FindIntroducer(string text, int from)
    {
        int index = text.AsSpan(from).IndexOfAny(Introducers);
        return index < 0 ? text.Length : from + index;
    }

    private static (int End, int Next) ScanSequence(string text, int start)
    {
        int position = start + 1;
        switch (text[start])
        {
            case '\u009B':
                return Same(ScanCsiBody(text, position));
            case Escape:
                return ScanEscape(text, position);
            default:
                return Same(ScanStringBody(text, position));
        }
    }

    private static (int End, int Next) ScanEscape(string text, int position)
    {
        if (position >= text.Length)
        {
            return Same(position);
        }

        char next = text[position];
        if (next == '[')
        {
            return Same(ScanCsiBody(text, position + 1));
        }

        if (StringOpeners.Contains(next))
        {
            return Same(ScanStringBody(text, position + 1));
        }

        return IsIntermediate(next) ? ScanNf(text, position) : Same(position + CharLength(text, position));
    }

    private static (int End, int Next) Same(int end)
    {
        return (end, end);
    }

    private static int ScanStringBody(string text, int position)
    {
        int found = text.AsSpan(position).IndexOfAny(StringEnds);
        if (found < 0)
        {
            return text.Length;
        }

        int bodyEnd = position + found;
        if (text[bodyEnd] != Escape)
        {
            return bodyEnd + 1;
        }

        return bodyEnd + 1 < text.Length && text[bodyEnd + 1] == '\\' ? bodyEnd + 2 : bodyEnd;
    }

    private static int ScanCsiBody(string text, int position)
    {
        int afterParameters = SkipWhile(text, position, IsParameter);
        int finalByte = SkipWhile(text, afterParameters, IsIntermediate);
        return finalByte < text.Length ? finalByte + CharLength(text, finalByte) : finalByte;
    }

    private static (int End, int Next) ScanNf(string text, int open)
    {
        int afterOpen = open + 1;
        if (afterOpen >= text.Length)
        {
            return (open, afterOpen);
        }

        int finalByte = SkipWhile(text, afterOpen, IsIntermediate);
        return Same(finalByte < text.Length ? finalByte + CharLength(text, finalByte) : finalByte);
    }

    private static bool IsParameter(char character)
    {
        return char.IsBetween(character, '\u0030', '\u003F');
    }

    private static bool IsIntermediate(char character)
    {
        return char.IsBetween(character, '\u0020', '\u002F');
    }

    private static int SkipWhile(string text, int position, Func<char, bool> predicate)
    {
        int index = position;
        while (index < text.Length && predicate(text[index]))
        {
            index++;
        }

        return index;
    }

    private static int CharLength(string text, int position)
    {
        return char.IsSurrogatePair(text, position) ? 2 : 1;
    }
}
