using System.Text;

namespace Snip.Bat;

/// <summary>Writes content to standard output as bytes, which bat copies whatever their encoding (ADR-0426). Under a
/// <see cref="StreamWriter"/>, as redirected streams and pagers have, the bytes stay as they are. Any other
/// writer (the console's own, the .NET API's, the MCP server's) has only text, which is UTF-8 here.</summary>
internal static class StandardOutputBytes
{
    /// <summary>Writes bytes after all the text already written.</summary>
    /// <param name="output">The output. One without a stream gets U+FFFD for bytes that are not UTF-8.</param>
    /// <param name="bytes">The bytes.</param>
    public static void Write(TextWriter output, ReadOnlySpan<byte> bytes)
    {
        if (output is not StreamWriter writer)
        {
            output.Write(Encoding.UTF8.GetString(bytes));
            return;
        }

        writer.Flush();
        writer.BaseStream.Write(bytes);
    }
}
