using System.Buffers;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// What bytes starting with Escape decode to, translated from fzf 0.76.0's <c>escSequence</c> and
/// <c>parseEscSequence</c> (<c>src/tui/light.go</c>, MIT): a terminal reply, <c>ctrl-alt-</c> a letter,
/// Alt and a key, a CSI or SS3 key, or an unknown sequence dropped whole so that the key after it is kept.
/// </summary>
internal static class EscapeSequenceParser
{
    /// <summary>The input at the start of <paramref name="buffer"/>, which starts with Escape.</summary>
    public static ParsedInput Parse(ReadOnlySpan<byte> buffer)
    {
        if (buffer.Length < 2)
        {
            return ParsedInput.OfKey(1, FzfKey.Escape);
        }

        ParsedInput? early = TerminalReplyParser.Parse(buffer) ?? ParseControlAlt(buffer[1]);
        if (early is not null)
        {
            return CheckFrame(buffer, early.Value);
        }

        int offset = buffer.Length > 2 && buffer[1] == InputFraming.Escape ? 1 : 0;
        ReadOnlySpan<byte> sequence = buffer[offset..];
        ParsedInput parsed = CheckFrame(sequence, ParseAfterEscape(sequence, offset == 1));
        return parsed with { Length = parsed.Length + offset };
    }

    /// <summary><c>ESC</c> and Ctrl-H is <c>ctrl-alt-backspace</c>; <c>ESC</c> and another of 1 to 26 is <c>ctrl-alt-</c> that letter.</summary>
    private static ParsedInput? ParseControlAlt(byte second) => second switch
    {
        8 => ParsedInput.OfKey(2, FzfKey.Backspace, FzfKeyModifiers.Ctrl | FzfKeyModifiers.Alt),
        >= 1 and <= 26 => new ParsedInput(ParsedInputKind.Key, 2, FzfKey.Character, FzfKeyModifiers.Ctrl | FzfKeyModifiers.Alt, new Rune('a' + second - 1)),
        _ => null,
    };

    private static ParsedInput ParseAfterEscape(ReadOnlySpan<byte> sequence, bool alt)
    {
        byte second = sequence[1];
        if (second == InputFraming.Escape)
        {
            return ParsedInput.OfKey(2, FzfKey.Escape);
        }

        if (second == 127)
        {
            return ParsedInput.OfKey(2, FzfKey.Backspace, FzfKeyModifiers.Alt);
        }

        ParsedInput? key = InputFraming.CsiIntroducer(second) ? CsiKeyParser.Parse(sequence, alt) : null;
        return key ?? ParseUnmatched(sequence);
    }

    /// <summary>
    /// A framed CSI or SS3 sequence longer than four bytes, or a framed string that reads as a terminal
    /// reply, is dropped whole; anything else is Alt and the character after the Escape.
    /// </summary>
    private static ParsedInput ParseUnmatched(ReadOnlySpan<byte> sequence)
    {
        int end = UnmatchedFrameEnd(sequence);
        if (end > 0)
        {
            return ParsedInput.Ignored(end);
        }

        // Go's ReadRune takes one byte of invalid UTF-8 as U+FFFD; .NET can take more.
        bool isValid = Rune.DecodeFromUtf8(sequence[1..], out Rune character, out int size) == OperationStatus.Done;
        return ParsedInput.OfCharacter(isValid ? 1 + size : 2, character, FzfKeyModifiers.Alt);
    }

    private static int UnmatchedFrameEnd(ReadOnlySpan<byte> sequence)
    {
        if (InputFraming.CsiIntroducer(sequence[1]))
        {
            int end = InputFraming.CsiEnd(sequence);
            return end > 4 ? end : 0;
        }

        bool isReply = InputFraming.StringIntroducer(sequence[1]) && InputFraming.StringEnd(sequence) > 0 && InputFraming.StringReply(sequence);
        return isReply ? InputFraming.StringEnd(sequence) : 0;
    }

    /// <summary>
    /// Checks a CSI or SS3 result against its frame, as fzf's <c>escSequence</c>: a dropped sequence never
    /// takes past its final byte, and a key matched on a prefix of a longer frame (more than four bytes) is
    /// dropped with the whole frame.
    /// </summary>
    private static ParsedInput CheckFrame(ReadOnlySpan<byte> sequence, ParsedInput parsed)
    {
        int end = FrameEnd(sequence);
        if (end <= 0)
        {
            return parsed;
        }

        ParsedInput clamped = parsed.IsIgnored && parsed.Length > end ? ParsedInput.Ignored(end) : parsed;
        return end > 4 && end > clamped.Length ? ParsedInput.Ignored(end) : clamped;
    }

    /// <summary>The length of the CSI or SS3 frame at the start of <paramref name="sequence"/>, or 0 or less when there is none.</summary>
    private static int FrameEnd(ReadOnlySpan<byte> sequence) =>
        sequence.Length >= 3 && InputFraming.CsiIntroducer(sequence[1]) ? InputFraming.CsiEnd(sequence) : 0;
}
