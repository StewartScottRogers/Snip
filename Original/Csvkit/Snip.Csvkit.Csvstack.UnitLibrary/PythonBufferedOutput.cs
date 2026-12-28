using System.Text;

namespace Snip.Csvkit.Csvstack;

/// <summary>
/// Holds csvstack's standard output back as CPython holds a redirected <c>sys.stdout</c> (its 131,072-byte
/// <c>BufferedWriter</c>): nothing reaches <paramref name="output"/> until more than that is held, or until this writer
/// is flushed or disposed. So a file that is both an input and where output is redirected still reads empty while
/// the output is small, and its rows are not stacked a second time, as with csvkit (BL-993).
/// Disposing flushes and leaves <paramref name="output"/> open.
/// </summary>
/// <param name="output">The writer the held text goes to.</param>
internal sealed class PythonBufferedOutput(TextWriter output) : TextWriter
{
    /// <summary>The characters held before they are written out (CPython 3.14's <c>io.DEFAULT_BUFFER_SIZE</c>).</summary>
    internal const int HeldCharacters = 131_072;

    private readonly StringBuilder held = new();

    /// <inheritdoc/>
    public override Encoding Encoding => output.Encoding;

    /// <inheritdoc/>
    public override void Write(char value)
    {
        held.Append(value);
        WriteOutWhenFull();
    }

    /// <inheritdoc/>
    public override void Write(string? value)
    {
        held.Append(value);
        WriteOutWhenFull();
    }

    /// <inheritdoc/>
    public override void Write(char[] buffer, int index, int count)
    {
        held.Append(buffer, index, count);
        WriteOutWhenFull();
    }

    /// <inheritdoc/>
    public override void Flush()
    {
        output.Write(held.ToString());
        held.Clear();
        output.Flush();
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Flush();
        }

        base.Dispose(disposing);
    }

    private void WriteOutWhenFull()
    {
        if (held.Length > HeldCharacters)
        {
            Flush();
        }
    }
}
