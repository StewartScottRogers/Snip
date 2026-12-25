using System.Text;

namespace Snip.StandardStreams;

/// <summary>
/// Passes text on to a console's writer, and calls back once, just before the first text that holds a control sequence (<c>ESC[</c>),
/// such as a colour. A hyperlink (<c>ESC]8</c>) alone does not count: eza leaves the console as it is for one (ADR-0450).
/// </summary>
/// <param name="console">The console's writer.</param>
/// <param name="beforeFirstEscape">What to do before the first control sequence.</param>
internal sealed class FirstEscapeWriter(TextWriter console, Action beforeFirstEscape) : TextWriter
{
    private const char Escape = '\u001b';
    private bool hasEscape;

    /// <inheritdoc/>
    public override Encoding Encoding => console.Encoding;

    /// <inheritdoc/>
    public override void Flush() => console.Flush();

    /// <inheritdoc/>
    public override void Write(char value)
    {
        LookAt([value]);
        console.Write(value);
    }

    /// <inheritdoc/>
    public override void Write(char[] buffer, int index, int count)
    {
        LookAt(buffer.AsSpan(index, count));
        console.Write(buffer, index, count);
    }

    /// <inheritdoc/>
    public override void Write(string? value)
    {
        LookAt(value);
        console.Write(value);
    }

    /// <inheritdoc/>
    public override void WriteLine(string? value)
    {
        LookAt(value);
        console.WriteLine(value);
    }

    // An ESC that ends the text counts too, because its [ may come in the next one.
    private void LookAt(ReadOnlySpan<char> text)
    {
        if (!hasEscape && (text.Contains("\u001b[", StringComparison.Ordinal) || text.EndsWith([Escape])))
        {
            hasEscape = true;
            beforeFirstEscape();
        }
    }
}
