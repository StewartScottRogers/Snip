using System.Buffers;
using System.Text;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// Where escape sequences end and whether one may still be arriving, translated from fzf 0.76.0's
/// <c>csiEnd</c>, <c>stringEnd</c>, <c>stringReply</c>, <c>stillArriving</c> and <c>incompleteEscape</c>
/// (<c>src/tui/light.go</c>, MIT).
/// </summary>
internal static class InputFraming
{
    /// <summary>The Escape byte.</summary>
    public const byte Escape = 0x1b;

    /// <summary>How far back from the end of the buffer fzf looks for a sequence still arriving.</summary>
    private const int EscapeLookback = 256;

    /// <summary>Whether a byte continues a CSI sequence (a parameter or intermediate byte).</summary>
    public static bool CsiContinues(byte value) => value is >= 0x20 and <= 0x3f;

    /// <summary>Whether a byte ends a CSI sequence.</summary>
    public static bool CsiFinal(byte value) => value is >= 0x40 and <= 0x7e;

    /// <summary>Whether the byte after Escape starts a CSI (<c>[</c>) or SS3 (<c>O</c>) sequence.</summary>
    public static bool CsiIntroducer(byte value) => value is (byte)'[' or (byte)'O';

    /// <summary>Whether the byte after Escape starts a DCS, OSC or APC string a terminal replies with.</summary>
    public static bool StringIntroducer(byte value) => value is (byte)'P' or (byte)']' or (byte)'_';

    /// <summary>Whether a byte ends an rxvt key such as <c>ESC[7~</c>: <c>~</c>, or <c>$</c>, <c>^</c>, <c>@</c> for its modifiers.</summary>
    public static bool RxvtKeyEnd(byte value) => value is (byte)'~' or (byte)'$' or (byte)'^' or (byte)'@';

    /// <summary>
    /// The length of the CSI or SS3 sequence at the start of <paramref name="buffer"/>, 0 while it has no
    /// final byte yet, or -1 when a byte that cannot continue it comes first. rxvt ends keys with <c>$</c>
    /// after at least one digit.
    /// </summary>
    public static int CsiEnd(ReadOnlySpan<byte> buffer)
    {
        bool digits = true;
        for (int index = 2; index < buffer.Length; index++)
        {
            byte value = buffer[index];
            if (EndsCsi(value, digits, index))
            {
                return index + 1;
            }

            if (!CsiContinues(value))
            {
                return -1;
            }

            digits &= char.IsAsciiDigit((char)value);
        }

        return 0;
    }

    /// <summary>Whether <paramref name="value"/> at <paramref name="index"/> ends a CSI sequence: a final byte, or an rxvt <c>$</c> after digits only.</summary>
    private static bool EndsCsi(byte value, bool digits, int index) =>
        CsiFinal(value) || (value == (byte)'$' && digits && index > 2);

    /// <summary>
    /// The length of the string sequence (DCS, OSC or APC) at the start of <paramref name="buffer"/>, or 0
    /// while nothing ends it: ST ends each, BEL ends an OSC, and another Escape ends it before itself.
    /// </summary>
    public static int StringEnd(ReadOnlySpan<byte> buffer)
    {
        bool bellEnds = buffer[1] == (byte)']';
        for (int index = 2; index < buffer.Length; index++)
        {
            int end = StringEndAt(buffer, index, bellEnds);
            if (end >= 0)
            {
                return end;
            }
        }

        return 0;
    }

    /// <summary>Whether a framed string sequence starts the way a terminal's reply does, not as Alt and typed text.</summary>
    public static bool StringReply(ReadOnlySpan<byte> buffer)
    {
        ReadOnlySpan<byte> payload = buffer[2..];
        return buffer[1] switch
        {
            (byte)']' => IsOscReply(payload),
            (byte)'P' => IsDcsReply(payload),
            _ => IsApcReply(payload),
        };
    }

    /// <summary>Whether the CSI or SS3 sequence at the start of <paramref name="buffer"/> is the only one in it and may still be completed.</summary>
    public static bool StillArriving(ReadOnlySpan<byte> buffer) =>
        !buffer[1..].Contains(Escape) && IncompleteEscape(buffer);

    /// <summary>Whether <paramref name="buffer"/> ends in a CSI or SS3 sequence with no final byte yet.</summary>
    public static bool IncompleteEscape(ReadOnlySpan<byte> buffer)
    {
        ReadOnlySpan<byte> tail = buffer.Length > EscapeLookback ? buffer[^EscapeLookback..] : buffer;
        int start = tail.LastIndexOf(Escape);
        if (start < 0 || tail.Length - start < 2)
        {
            return false;
        }

        return CsiIntroducer(tail[start + 1]) && CsiEnd(tail[start..]) == 0;
    }

    /// <summary>Whether <paramref name="buffer"/> ends in an Escape that is not the second of two, which may be the start of an Alt key.</summary>
    public static bool EndsInLoneEscape(ReadOnlySpan<byte> buffer) =>
        buffer[^1] == Escape && (buffer.Length == 1 || buffer[^2] != Escape);

    /// <summary>Whether <paramref name="buffer"/> ends in the first bytes of a UTF-8 character whose last bytes have not come yet.</summary>
    public static bool EndsInPartialCharacter(ReadOnlySpan<byte> buffer)
    {
        int start = Math.Max(0, buffer.Length - 3);
        for (int index = buffer.Length - 1; index >= start; index--)
        {
            if (!IsContinuationByte(buffer[index]))
            {
                return Rune.DecodeFromUtf8(buffer[index..], out _, out _) == OperationStatus.NeedMoreData;
            }
        }

        return false;
    }

    private static bool IsContinuationByte(byte value) => (value & 0xc0) == 0x80;

    /// <summary>The length of a string sequence ended at <paramref name="index"/>, 0 when its end may still be arriving, or -1 when it goes on.</summary>
    private static int StringEndAt(ReadOnlySpan<byte> buffer, int index, bool bellEnds)
    {
        byte value = buffer[index];
        if (value == 0x07 && bellEnds)
        {
            return index + 1;
        }

        if (value != Escape)
        {
            return -1;
        }

        if (index + 1 == buffer.Length)
        {
            return 0;
        }

        return buffer[index + 1] == (byte)'\\' ? index + 2 : index;
    }

    private static bool IsOscReply(ReadOnlySpan<byte> payload)
    {
        int digits = payload.IndexOfAnyExceptInRange((byte)'0', (byte)'9');
        return digits > 0 && payload[digits] == (byte)';';
    }

    /// <summary>
    /// Whether a DCS payload is XTVERSION's reply (<c>&gt;|</c> or <c>!|</c>) or DECRQSS's or XTGETTCAP's
    /// (<c>1$r</c>, <c>0+r</c>). A framed DCS has its ST, so the payload always holds two bytes or more.
    /// </summary>
    private static bool IsDcsReply(ReadOnlySpan<byte> payload) =>
        payload[1] == (byte)'|' ? payload[0] is (byte)'>' or (byte)'!' : IsSettingReply(payload);

    private static bool IsSettingReply(ReadOnlySpan<byte> payload) =>
        payload.Length >= 3 && IsZeroOrOne(payload[0]) && IsDollarOrPlus(payload[1]) && payload[2] == (byte)'r';

    private static bool IsZeroOrOne(byte value) => value is (byte)'0' or (byte)'1';

    private static bool IsDollarOrPlus(byte value) => value is (byte)'$' or (byte)'+';

    private static bool IsApcReply(ReadOnlySpan<byte> payload) =>
        payload.Length >= 3 && payload[0] == (byte)'G' && char.IsAsciiLetter((char)payload[1]) && payload[2] == (byte)'=';
}
