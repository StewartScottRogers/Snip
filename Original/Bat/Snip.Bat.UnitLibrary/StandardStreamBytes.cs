using System.Text;

namespace Snip.Bat;

/// <summary>Reads and writes a run's standard streams as bytes, which bat copies whatever their encoding (ADR-0426). Under a
/// <see cref="StreamReader"/> or <see cref="StreamWriter"/>, as redirected streams and pagers have, the bytes stay as they are. Any other
/// reader or writer (the console's own, the .NET API's, the MCP server's) has only text, which is UTF-8 here.</summary>
internal static class StandardStreamBytes
{
    /// <summary>Reads all that is left of an input.</summary>
    /// <param name="input">The input, of which nothing has been read as text.</param>
    /// <returns>Its bytes.</returns>
    public static byte[] ReadToEnd(TextReader input)
    {
        if (input is not StreamReader reader)
        {
            return Encoding.UTF8.GetBytes(input.ReadToEnd());
        }

        using MemoryStream bytes = new();
        reader.BaseStream.CopyTo(bytes);
        return bytes.ToArray();
    }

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
