using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Snip.Command.Abstractions;

namespace Snip.Mcp;

/// <summary>The outcome of one MCP tool call.</summary>
/// <param name="ExitCode">The command's exit code, which means what its upstream says it means.</param>
/// <param name="StandardOutput">Everything the command wrote to standard output.</param>
/// <param name="StandardError">Everything the command wrote to standard error.</param>
/// <param name="IsError">
/// <see langword="true"/> when the command never ran, or was stopped before its end: the tool's arguments were refused, or the
/// command wrote more than one call returns, needed too much memory or failed. A command that ran to its end is never an error
/// here, whatever its exit code.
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
    public string ToJson() => Encoding.UTF8.GetString(ToUtf8Json());

    /// <summary>Creates the result of a call whose command did not run to its end.</summary>
    /// <param name="toolName">The tool called.</param>
    /// <param name="reason">Why, and what the caller can do.</param>
    /// <returns>An error with no standard output and the exit code of a usage error.</returns>
    internal static SnipToolResult Failure(string toolName, string reason) =>
        new(SnipExitCodes.UsageError, string.Empty, $"{toolName}: {reason}", IsError: true);

    /// <summary>Writes what <see cref="ToJson"/> does, in UTF-8.</summary>
    /// <returns>The JSON text.</returns>
    internal byte[] ToUtf8Json()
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

        return buffer.WrittenSpan.ToArray();
    }
}
