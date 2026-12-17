using System.Text;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Writes to the output stream and counts the bytes written, for <c>--stats</c>' bytes printed.</summary>
/// <param name="stream">The stream written to.</param>
internal sealed class CountingOutput(Stream stream)
{
    /// <summary>Gets the number of bytes written so far.</summary>
    public long BytesWritten { get; private set; }

    /// <summary>Writes bytes.</summary>
    /// <param name="bytes">The bytes to write.</param>
    public void Write(ReadOnlySpan<byte> bytes)
    {
        stream.Write(bytes);
        BytesWritten += bytes.Length;
    }

    /// <summary>Writes one byte.</summary>
    /// <param name="value">The byte to write.</param>
    public void Write(byte value) => Write([value]);

    /// <summary>Writes text as UTF-8.</summary>
    /// <param name="text">The text to write.</param>
    public void Write(string text) => Write(Encoding.UTF8.GetBytes(text));
}
