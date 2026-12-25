using System.Globalization;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>
/// Reads JSON text as jq-1.8.2's <c>src/jv_parse.c</c> does, from which it is translated: values one
/// after another, <c>--seq</c> records, <c>--stream</c> events and jq's parse error messages, with
/// lines and byte columns. Feed it buffers with <see cref="SetBuffer"/> and take results with <see cref="Next"/>.
/// </summary>
/// <param name="options">How to read: whole values, <c>--seq</c>, <c>--stream</c>, <c>--stream-errors</c>.</param>
/// <param name="cancellation">The cancellation of the run.</param>
public sealed class JqJsonParser(JqParserOptions options, CancellationToken cancellation = default)
{
    private const byte RecordSeparator = 0x1E;
    private static readonly byte[] ByteOrderMark = [0xEF, 0xBB, 0xBF];

    private readonly JqParserState state = new(options);
    private ReadOnlyMemory<byte> buffer;
    private bool hasBuffer;
    private bool bufferIsPartial;
    private bool atEnd;
    private int byteOrderMarkPosition;
    private bool malformedByteOrderMark;

    /// <summary>Gets the number of bytes of the current buffer not read yet.</summary>
    public int Remaining => buffer.Length;

    /// <summary>
    /// Gives the parser its next buffer, once the last one is read. A UTF-8 byte order mark at the
    /// start of the input is skipped.
    /// </summary>
    /// <param name="bytes">The next bytes of the input.</param>
    /// <param name="isPartial"><see langword="true"/> when more buffers follow; <see langword="false"/> for the last one.</param>
    public void SetBuffer(ReadOnlyMemory<byte> bytes, bool isPartial)
    {
        while (!bytes.IsEmpty && byteOrderMarkPosition < ByteOrderMark.Length)
        {
            if (bytes.Span[0] == ByteOrderMark[byteOrderMarkPosition])
            {
                bytes = bytes[1..];
                byteOrderMarkPosition++;
            }
            else
            {
                malformedByteOrderMark = byteOrderMarkPosition != 0;
                byteOrderMarkPosition = ByteOrderMark.Length;
            }
        }

        buffer = bytes;
        hasBuffer = true;
        bufferIsPartial = isPartial;
    }

    /// <summary>Reads the next value, event or parse error from the buffers given so far.</summary>
    /// <returns>A value, an error, <see cref="JqReadResult.NeedInput"/> when a partial buffer ran out, or <see cref="JqReadResult.End"/>.</returns>
    public JqReadResult Next()
    {
        if (atEnd || !hasBuffer)
        {
            return atEnd ? JqReadResult.End : JqReadResult.NeedInput;
        }

        JqReadResult? malformed = malformedByteOrderMark ? MalformedByteOrderMark() : null;
        return malformed ?? NextFromBuffer();
    }

    private JqReadResult NextFromBuffer()
    {
        JqValue? pending = state.Streaming ? state.TakeDone() : null;
        return pending is not null ? Value(pending) : ReadBuffer();
    }

    private JqReadResult? MalformedByteOrderMark()
    {
        if (!state.Seq)
        {
            // jv_parse.c would report it on every call; jq stops at the first parse error
            // outside --seq, so the input ends here.
            atEnd = true;
            return JqReadResult.FromError("Malformed BOM");
        }

        state.Reset();
        return null;
    }

    private JqReadResult ReadBuffer()
    {
        while (!buffer.IsEmpty)
        {
            cancellation.ThrowIfCancellationRequested();
            byte character = buffer.Span[0];
            buffer = buffer[1..];
            JqReadResult? result = ReadByte(character);
            if (result is not null)
            {
                return result;
            }
        }

        return bufferIsPartial ? JqReadResult.NeedInput : AtEndOfInput();
    }

    private JqReadResult? ReadByte(byte character)
    {
        if (state.Scan == JqScanState.WaitingForRecordSeparator)
        {
            SkipWhileWaiting(character);
            return null;
        }

        string? error = JqScanner.Scan(state, character, out JqValue? done, out bool produced);
        if (error is not null)
        {
            return Error(error, character);
        }

        return produced ? (done is null ? JqReadResult.NeedInput : Value(done)) : null;
    }

    private void SkipWhileWaiting(byte character)
    {
        if (character == (byte)'\n')
        {
            state.Line++;
            state.Column = 0;
        }
        else
        {
            state.Column++;
        }

        if (character == RecordSeparator)
        {
            state.Scan = JqScanState.Normal;
        }
    }

    private JqReadResult Error(string message, byte character)
    {
        string located = message + Position();
        if (character != RecordSeparator && state.Seq)
        {
            // jv_parse.c sets the wait for an RS and then resets the parser, which ends the wait:
            // jq-1.8.2 says it needs an RS but reads straight on (measured: `RS "a RS b" ` reports
            // no abandoned text at the end).
            JqReadResult resync = MakeError(located + " (need RS to resync)");
            state.Reset();
            return resync;
        }

        JqReadResult result = MakeError(located);
        state.Reset();
        if (!state.Seq)
        {
            buffer = ReadOnlyMemory<byte>.Empty;
            hasBuffer = false;
        }

        return result;
    }

    private JqReadResult AtEndOfInput()
    {
        atEnd = true;
        if (state.Scan == JqScanState.WaitingForRecordSeparator)
        {
            return MakeError("Unfinished abandoned text at EOF" + Position());
        }

        string? error = state.Scan != JqScanState.Normal ? "Unfinished string" : JqLiteralToken.Finish(state);
        error ??= state.IsInsideValue() ? "Unfinished JSON term" : null;
        if (error is not null)
        {
            JqReadResult result = MakeError(error + " at EOF" + Position());
            state.Reset();
            state.Scan = JqScanState.WaitingForRecordSeparator;
            return result;
        }

        return LastValue();
    }

    private JqReadResult LastValue()
    {
        JqValue? last = state.Next;
        state.Next = null;
        if (last is null)
        {
            return JqReadResult.End;
        }

        if (state.Streaming)
        {
            return Value(new JqArray([state.PathCopy, last]));
        }

        // A value still pending here is a literal the end of the input finished, so the last byte
        // was never whitespace, the other half of jv_parse.c's test.
        return state.Seq && last is JqNumber
            ? MakeError("Potentially truncated top-level numeric value at EOF" + Position())
            : Value(last);
    }

    private JqReadResult MakeError(string message)
    {
        return state.StreamErrors
            ? Value(new JqArray([new JqString(message), state.PathCopy]))
            : JqReadResult.FromError(message);
    }

    private string Position()
    {
        return string.Create(CultureInfo.InvariantCulture, $" at line {state.Line}, column {state.Column}");
    }

    private static JqReadResult Value(JqValue value)
    {
        return JqReadResult.FromValue(value);
    }
}
