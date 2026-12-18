using System.Buffers;
using System.Text;

namespace Snip.Fzf.Terminal.Screen;

/// <summary>
/// Reads terminal output a chunk at a time and tells an <see cref="IAnsiSequenceReceiver"/> what it holds:
/// UTF-8 characters, C0 controls, escape sequences and control sequences. A character or sequence split
/// across two chunks is put back together. Control strings (OSC, DCS, SOS, PM, APC) are skipped up to BEL
/// or <c>ESC \</c>; CAN and SUB abandon a sequence; a control sequence longer than
/// <see cref="MaximumSequenceLength"/> bytes, or a malformed one, is skipped whole.
/// </summary>
/// <param name="receiver">Where the decoded output goes.</param>
internal sealed class AnsiSequenceDecoder(IAnsiSequenceReceiver receiver)
{
    /// <summary>The most bytes kept between <c>ESC [</c> and a final byte.</summary>
    public const int MaximumSequenceLength = 256;

    private const byte Escape = 0x1B;
    private const byte Cancel = 0x18;
    private const byte Substitute = 0x1A;
    private const byte Bell = 0x07;
    private const byte Delete = 0x7F;
    private const string ControlStringIntroducers = "]PX^_";

    private readonly byte[] pendingUtf8 = new byte[4];
    private readonly StringBuilder sequence = new();
    private int pendingUtf8Length;
    private bool sequenceOverflowed;
    private DecoderState state = DecoderState.Ground;

    private enum DecoderState
    {
        Ground,
        Escape,
        ControlSequence,
        ControlString,
        ControlStringEscape,
    }

    /// <summary>Reads the next chunk of output.</summary>
    /// <param name="bytes">The bytes, as the program wrote them.</param>
    public void Decode(ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            DecodeByte(value);
        }
    }

    private void DecodeByte(byte value)
    {
        switch (state)
        {
            case DecoderState.Ground:
                DecodeGround(value);
                break;
            case DecoderState.Escape:
                DecodeEscape(value);
                break;
            case DecoderState.ControlSequence:
                DecodeControlSequence(value);
                break;
            case DecoderState.ControlString:
                DecodeControlString(value);
                break;
            default:
                DecodeControlStringEscape(value);
                break;
        }
    }

    private void DecodeGround(byte value)
    {
        if (value >= 0x80)
        {
            AddUtf8Byte(value);
            return;
        }

        FlushIncompleteUtf8();
        if (value < 0x20)
        {
            ExecuteControl(value);
        }
        else if (value != Delete)
        {
            receiver.Print(new Rune(value));
        }
    }

    private void AddUtf8Byte(byte value)
    {
        pendingUtf8[pendingUtf8Length++] = value;
        OperationStatus status = Rune.DecodeFromUtf8(pendingUtf8.AsSpan(0, pendingUtf8Length), out Rune rune, out int consumed);
        if (status == OperationStatus.NeedMoreData)
        {
            return;
        }

        byte[] rest = pendingUtf8.AsSpan(consumed, pendingUtf8Length - consumed).ToArray();
        pendingUtf8Length = 0;
        receiver.Print(rune);
        foreach (byte restByte in rest)
        {
            AddUtf8Byte(restByte);
        }
    }

    private void FlushIncompleteUtf8()
    {
        if (pendingUtf8Length == 0)
        {
            return;
        }

        pendingUtf8Length = 0;
        receiver.Print(Rune.ReplacementChar);
    }

    private void ExecuteControl(byte value)
    {
        if (value == Escape)
        {
            BeginSequence(DecoderState.Escape);
        }
        else if (value is Cancel or Substitute)
        {
            state = DecoderState.Ground;
        }
        else
        {
            receiver.Execute(value);
        }
    }

    private void DecodeEscape(byte value)
    {
        if (value < 0x20)
        {
            ExecuteControl(value);
        }
        else if (value < 0x30)
        {
            AppendToSequence(value);
        }
        else if (value < Delete)
        {
            FinishEscape((char)value);
        }
        else
        {
            state = DecoderState.Ground;
        }
    }

    private void FinishEscape(char final)
    {
        state = DecoderState.Ground;
        if (sequence.Length > 0)
        {
            DispatchEscape(final);
        }
        else if (final == '[')
        {
            BeginSequence(DecoderState.ControlSequence);
        }
        else if (ControlStringIntroducers.Contains(final))
        {
            state = DecoderState.ControlString;
        }
        else
        {
            DispatchEscape(final);
        }
    }

    private void DispatchEscape(char final)
    {
        if (!sequenceOverflowed)
        {
            receiver.EscapeSequence(sequence.ToString(), final);
        }
    }

    private void DecodeControlSequence(byte value)
    {
        if (value < 0x20)
        {
            ExecuteControl(value);
        }
        else if (value < 0x40)
        {
            AppendToSequence(value);
        }
        else if (value < Delete)
        {
            state = DecoderState.Ground;
            DispatchControlSequence((char)value);
        }
    }

    private void DispatchControlSequence(char final)
    {
        ControlSequence? parsed = sequenceOverflowed ? null : ControlSequence.Parse(sequence.ToString(), final);
        if (parsed is not null)
        {
            receiver.ControlSequence(parsed);
        }
    }

    private void DecodeControlString(byte value)
    {
        if (value == Escape)
        {
            state = DecoderState.ControlStringEscape;
        }
        else if (value is Bell or Cancel or Substitute)
        {
            state = DecoderState.Ground;
        }
    }

    private void DecodeControlStringEscape(byte value)
    {
        if (value == '\\')
        {
            state = DecoderState.Ground;
            return;
        }

        BeginSequence(DecoderState.Escape);
        DecodeEscape(value);
    }

    private void BeginSequence(DecoderState next)
    {
        state = next;
        sequence.Clear();
        sequenceOverflowed = false;
    }

    private void AppendToSequence(byte value)
    {
        if (sequence.Length < MaximumSequenceLength)
        {
            sequence.Append((char)value);
        }
        else
        {
            sequenceOverflowed = true;
        }
    }
}
