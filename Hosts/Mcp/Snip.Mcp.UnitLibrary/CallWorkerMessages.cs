using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>
/// The two messages between the server and a call's worker process: the call, and its answer. Each is its length in bytes, four
/// bytes little-endian, and then that many bytes, so a worker that ends early leaves a message the server knows is not whole.
/// </summary>
internal static class CallWorkerMessages
{
    /// <summary>
    /// The longest answer accepted, far above the longest a worker sends (ADR-0348), so that a command that writes to the process's
    /// own standard output cannot make the server allocate without end.
    /// </summary>
    internal const int MaximumLength = 32 * 1024 * 1024;

    /// <summary>Sends a call.</summary>
    /// <param name="stream">The worker's input.</param>
    /// <param name="request">The call.</param>
    public static void WriteRequest(Stream stream, CallWorkerRequest request)
    {
        stream.Write(Frame(writer => WriteRequest(writer, request)));
        stream.Flush();
    }

    /// <summary>Receives a call.</summary>
    /// <param name="stream">The worker's own input.</param>
    /// <returns>The call.</returns>
    /// <exception cref="EndOfStreamException">The server sent no whole call.</exception>
    public static CallWorkerRequest ReadRequest(Stream stream)
    {
        byte[] length = new byte[sizeof(int)];
        stream.ReadExactly(length);
        byte[] message = new byte[BinaryPrimitives.ReadInt32LittleEndian(length)];
        stream.ReadExactly(message);
        JsonElement json = JsonElement.Parse(message);
        return new CallWorkerRequest(json[0].GetInt32(), json[1].GetInt64(), json[2].GetString()!, json[3]);
    }

    /// <summary>Sends an answer.</summary>
    /// <param name="stream">The worker's own output.</param>
    /// <param name="answer">The answer.</param>
    public static void WriteAnswer(Stream stream, CallWorkerAnswer answer)
    {
        byte[] message = new byte[sizeof(int) + 1 + answer.Json.Length];
        BinaryPrimitives.WriteInt32LittleEndian(message, 1 + answer.Json.Length);
        message[sizeof(int)] = answer.IsError ? (byte)1 : (byte)0;
        answer.Json.CopyTo(message, sizeof(int) + 1);
        stream.Write(message);
        stream.Flush();
    }

    /// <summary>Receives an answer.</summary>
    /// <param name="stream">The worker's output.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="EndOfStreamException">The worker ended before it had sent a whole answer.</exception>
    /// <exception cref="InvalidDataException">The worker sent something else.</exception>
    public static CallWorkerAnswer ReadAnswer(Stream stream)
    {
        byte[] length = new byte[sizeof(int)];
        stream.ReadExactly(length);
        int count = BinaryPrimitives.ReadInt32LittleEndian(length);
        if (count is < 1 or > MaximumLength)
        {
            throw new InvalidDataException($"The process that ran the command sent an answer of {count} bytes.");
        }

        byte[] message = new byte[count];
        stream.ReadExactly(message);
        return new CallWorkerAnswer(message[0] != 0, message[1..]);
    }

    private static ReadOnlySpan<byte> Frame(Action<Utf8JsonWriter> write)
    {
        ArrayBufferWriter<byte> buffer = new();
        buffer.Write(stackalloc byte[sizeof(int)]);
        using (Utf8JsonWriter writer = new(buffer))
        {
            write(writer);
        }

        BinaryPrimitives.WriteInt32LittleEndian(MemoryMarshal.AsMemory(buffer.WrittenMemory).Span, buffer.WrittenCount - sizeof(int));
        return buffer.WrittenSpan;
    }

    private static void WriteRequest(Utf8JsonWriter writer, CallWorkerRequest request)
    {
        writer.WriteStartArray();
        writer.WriteNumberValue(request.ServerProcessId);
        writer.WriteNumberValue(request.MemoryLimit);
        writer.WriteStringValue(request.ToolName);

        // As the client sent it: a string that is not valid Unicode cannot be read and written again, and the worker says so.
        writer.WriteRawValue(JsonMarshal.GetRawUtf8Value(request.Arguments), skipInputValidation: true);
        writer.WriteEndArray();
    }
}
