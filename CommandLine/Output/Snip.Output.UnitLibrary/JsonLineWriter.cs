using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Snip.Output;

/// <summary>
/// Writes <c>--output json</c> results as JSON lines: one compact JSON value per line, ended by a
/// newline. Values are written through <see cref="Utf8JsonWriter"/> or a source-generated
/// <see cref="JsonTypeInfo{T}"/>, so nothing needs reflection under Native AOT.
/// </summary>
/// <param name="output">Standard output.</param>
public sealed class JsonLineWriter(TextWriter output)
{
    private static readonly JsonWriterOptions WriterOptions = new() { Indented = false };

    /// <summary>Writes one value that <paramref name="writeValue"/> builds, and a newline.</summary>
    /// <param name="writeValue">Writes exactly one JSON value to the writer it is given.</param>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task WriteLineAsync(Action<Utf8JsonWriter> writeValue, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(writeValue);
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer, WriterOptions))
        {
            writeValue(writer);
        }

        string line = Encoding.UTF8.GetString(buffer.WrittenSpan) + "\n";
        return output.WriteAsync(line.AsMemory(), cancellation);
    }

    /// <summary>Writes one value through its source-generated type information, and a newline.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="typeInfo">The value's type information from a <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task WriteLineAsync<T>(T value, JsonTypeInfo<T> typeInfo, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        return WriteLineAsync(writer => JsonSerializer.Serialize(writer, value, typeInfo), cancellation);
    }
}
