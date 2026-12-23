using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// Replies to fzf's startup queries, which fzf 0.76.0 matches before any key (<c>offsetRegexpBegin</c> and
/// <c>pasteModeRegexpBegin</c> in <c>src/tui/light.go</c>): a cursor position report <c>ESC[row;colR</c>,
/// which also takes a modified F3 (<c>ESC[1;5R</c>), and the bracketed paste mode report
/// <c>ESC[?2004;Ps$y</c>.
/// </summary>
internal static class TerminalReplyParser
{
    /// <summary>How many bytes of an unfinished paste mode report are kept: more than a report has, so one that never ends takes no more memory.</summary>
    private const int LongestUnfinishedReport = 64;

    /// <summary>What a paste mode report starts with, up to its answer.</summary>
    private static ReadOnlySpan<byte> PasteModeReply => "\e[?2004;"u8;

    /// <summary>Enough of <see cref="PasteModeReply"/> to know a broken report by: no key sends it, and the keys Alt-[ and ? alone are not taken for it.</summary>
    private static ReadOnlySpan<byte> PasteModeReplyStart => PasteModeReply[..4];

    /// <summary>The reply at the start of <paramref name="sequence"/>, or null when it is not one.</summary>
    public static ParsedInput? Parse(ReadOnlySpan<byte> sequence) =>
        ParseCursorPosition(sequence) ?? ParsePasteMode(sequence);

    /// <summary>
    /// How many bytes to drop from the end of <paramref name="pending"/> because they only lengthen a paste mode report that
    /// has not ended; 0 when it is something else, has ended or is still short.
    /// </summary>
    public static int EndlessReportExcess(ReadOnlySpan<byte> pending)
    {
        bool isEndless = pending.Length > LongestUnfinishedReport && pending.StartsWith(PasteModeReplyStart) && ParametersEnd(pending) == pending.Length;
        return isEndless ? pending.Length - LongestUnfinishedReport : 0;
    }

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

    /// <summary>
    /// A bracketed paste mode report, or one that is malformed or unfinished, which is dropped up to its final byte or the
    /// byte that broke it off. fzf types the start of a report that is broken off into the query; Snip does not (ADR-0231).
    /// </summary>
    private static ParsedInput? ParsePasteMode(ReadOnlySpan<byte> sequence)
    {
        if (!sequence.StartsWith(PasteModeReplyStart))
        {
            return null;
        }

        int end = ParametersEnd(sequence);
        int length = end < sequence.Length && InputFraming.CsiFinal(sequence[end]) ? end + 1 : end;
        return IsWholeReport(sequence[..length])
            ? ParsedInput.OfEvent(length, new FzfPasteModeReportEvent(sequence[PasteModeReply.Length] - '0'))
            : ParsedInput.Ignored(length);
    }

    /// <summary>Whether a sequence reads <c>ESC[?2004;0$y</c> to <c>ESC[?2004;4$y</c>.</summary>
    private static bool IsWholeReport(ReadOnlySpan<byte> sequence) =>
        sequence.Length == PasteModeReply.Length + 3
        && sequence.StartsWith(PasteModeReply)
        && sequence[PasteModeReply.Length] is >= (byte)'0' and <= (byte)'4'
        && sequence.EndsWith("$y"u8);

    /// <summary>The index of the first byte after <see cref="PasteModeReplyStart"/> that does not continue the report, or the length when each does.</summary>
    private static int ParametersEnd(ReadOnlySpan<byte> sequence)
    {
        int end = PasteModeReplyStart.Length;
        while (end < sequence.Length && InputFraming.CsiContinues(sequence[end]))
        {
            end++;
        }

        return end;
    }
}
