using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// Replies to fzf's startup queries, which fzf 0.76.0 matches before any key (<c>offsetRegexpBegin</c> and
/// <c>pasteModeRegexpBegin</c> in <c>src/tui/light.go</c>): a cursor position report <c>ESC[row;colR</c>,
/// which also takes a modified F3 (<c>ESC[1;5R</c>), and the bracketed paste mode report
/// <c>ESC[?2004;Ps$y</c>, which is dropped.
/// </summary>
internal static class TerminalReplyParser
{
    /// <summary>The reply at the start of <paramref name="sequence"/>, or null when it is not one.</summary>
    public static ParsedInput? Parse(ReadOnlySpan<byte> sequence) =>
        ParseCursorPosition(sequence) ?? ParsePasteMode(sequence);

    private static ParsedInput? ParseCursorPosition(ReadOnlySpan<byte> sequence)
    {
        if (sequence[1] != (byte)'[')
        {
            return null;
        }

        int rowEnd = DigitsEnd(sequence, 2, (byte)';');
        int columnEnd = rowEnd < 0 ? -1 : DigitsEnd(sequence, rowEnd + 1, (byte)'R');
        if (columnEnd < 0)
        {
            return null;
        }

        int row = ToInteger(sequence[2..rowEnd]);
        int column = ToInteger(sequence[(rowEnd + 1)..columnEnd]);
        int length = columnEnd + 1;
        return row > 0 && column > 0
            ? ParsedInput.OfEvent(length, new FzfCursorPositionEvent(row - 1, column - 1))
            : ParsedInput.Ignored(length);
    }

    /// <summary>The index of <paramref name="terminator"/> after one or more digits from <paramref name="start"/>, or -1.</summary>
    private static int DigitsEnd(ReadOnlySpan<byte> sequence, int start, byte terminator)
    {
        int end = start;
        while (end < sequence.Length && char.IsAsciiDigit((char)sequence[end]))
        {
            end++;
        }

        return end > start && end < sequence.Length && sequence[end] == terminator ? end : -1;
    }

    private static int ToInteger(ReadOnlySpan<byte> digits) =>
        int.TryParse(Encoding.ASCII.GetString(digits), NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : 0;

    private static ParsedInput? ParsePasteMode(ReadOnlySpan<byte> sequence)
    {
        ReadOnlySpan<byte> reply = "\e[?2004;"u8;
        bool matches = sequence.Length >= reply.Length + 3 && sequence.StartsWith(reply)
            && sequence[reply.Length] is >= (byte)'0' and <= (byte)'4'
            && sequence[(reply.Length + 1)..].StartsWith("$y"u8);
        return matches ? ParsedInput.Ignored(reply.Length + 3) : null;
    }
}
