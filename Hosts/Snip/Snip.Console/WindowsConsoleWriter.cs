using System.Text;

namespace Snip.Console;

/// <summary>
/// Writes text to a Windows console as the UTF-16 it is, so that the console's code page does not turn characters into <c>?</c>
/// (ADR-0485). Every write reaches the console at once, but for a high surrogate that ends it, which waits for the next one.
/// </summary>
/// <param name="writeUnits">Writes UTF-16 code units to the console, all of them.</param>
internal sealed class WindowsConsoleWriter(Action<ReadOnlyMemory<char>> writeUnits) : TextWriter
{
    /// <summary>The most code units one call of the console is given.</summary>
    internal const int MostUnitsAtOnce = 8192;

    private char? heldHighSurrogate;

    /// <inheritdoc/>
    public override Encoding Encoding => Encoding.Unicode;

    /// <inheritdoc/>
    public override void Write(char value) => Write(new ReadOnlySpan<char>(in value));

    /// <inheritdoc/>
    public override void Write(char[] buffer, int index, int count) => Write(buffer.AsSpan(index, count));

    /// <inheritdoc/>
    public override void Write(string? value) => Write(value.AsSpan());

    /// <inheritdoc/>
    public override void Write(ReadOnlySpan<char> buffer)
    {
        if (buffer.IsEmpty)
        {
            return;
        }

        char[] text = heldHighSurrogate is char held ? [held, .. buffer] : buffer.ToArray();
        heldHighSurrogate = char.IsHighSurrogate(text[^1]) ? text[^1] : null;
        WriteInPieces(text.AsMemory(0, text.Length - (heldHighSurrogate is null ? 0 : 1)));
    }

    /// <inheritdoc/>
    public override void Flush()
    {
        if (heldHighSurrogate is char held)
        {
            heldHighSurrogate = null;
            writeUnits(new[] { held });
        }
    }

    // A surrogate pair is not split between two pieces.
    private void WriteInPieces(ReadOnlyMemory<char> text)
    {
        while (!text.IsEmpty)
        {
            int length = Math.Min(text.Length, MostUnitsAtOnce);
            if (length < text.Length && char.IsHighSurrogate(text.Span[length - 1]))
            {
                length--;
            }

            writeUnits(text[..length]);
            text = text[length..];
        }
    }
}
