using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>The outcome of one MCP tool call.</summary>
/// <param name="ExitCode">The command's exit code, which means what its upstream says it means.</param>
/// <param name="StandardOutput">Everything the command wrote to standard output.</param>
/// <param name="StandardError">Everything the command wrote to standard error.</param>
/// <param name="IsError">
/// <see langword="true"/> when the tool's arguments were refused, so the command never ran, or when the command was stopped
/// because it wrote more than one call returns. A command that ran to its end is never an error here, whatever its exit code.
/// </param>
public sealed record SnipToolResult(int ExitCode, string StandardOutput, string StandardError, bool IsError)
{
    // The JSON goes into a JSON-RPC message, never into HTML, so only what JSON itself requires is escaped.
    private static readonly JsonWriterOptions s_writerOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// Writes the exit code and both streams as one JSON object, with the properties <c>exitCode</c>,
    /// <c>standardOutput</c> and <c>standardError</c>.
    /// </summary>
    /// <returns>The JSON text.</returns>
    public string ToJson()
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer, s_writerOptions))
        {
            writer.WriteStartObject();
            writer.WriteNumber("exitCode", ExitCode);
            writer.WriteString("standardOutput", StandardOutput);
            writer.WriteString("standardError", StandardError);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
