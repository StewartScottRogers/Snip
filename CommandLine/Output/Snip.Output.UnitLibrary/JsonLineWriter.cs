using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Snip.Output;

/// <summary>
/// Writes results as JSON lines: one compact JSON value, then a line feed, on every platform.
/// Most characters outside ASCII are written as themselves; an unpaired surrogate, which a Windows
/// file name can hold, is written as <c>\uFFFD</c>.
/// </summary>
/// <param name="output">Where the lines go. The caller keeps ownership and flushes it.</param>
public sealed class JsonLineWriter(TextWriter output)
{
    private static readonly JsonWriterOptions CompactUnescaped = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Indented = false,
    };

    private readonly TextWriter _output = output ?? throw new ArgumentNullException(nameof(output));

    /// <summary>Writes one value as one line of JSON.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value to write.</param>
    /// <param name="typeInfo">
    /// The source-generated description of <typeparamref name="T"/>, from the caller's own
    /// <see cref="System.Text.Json.Serialization.JsonSerializerContext"/>. Its naming and ignore
    /// rules apply; its indentation and encoder do not, so a value never spans two lines.
    /// </param>
    public void Write<T>(T value, JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);

        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, CompactUnescaped))
        {
            JsonSerializer.Serialize(json, value, typeInfo);
        }

        _output.Write(Encoding.UTF8.GetString(buffer.WrittenSpan));
        _output.Write('\n');
    }
}
