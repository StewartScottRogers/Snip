using System.Text;

namespace Snip.Gdu;

/// <summary>A standard output that keeps each write apart and calls the test before it keeps one.</summary>
/// <param name="onWrite">Called with the text about to be kept; an exception it throws reaches the command.</param>
internal sealed class RecordingWriter(Action<string> onWrite) : TextWriter
{
    /// <summary>Gets each write's text, in order.</summary>
    public List<string> Writes { get; } = [];

    public override Encoding Encoding => Encoding.UTF8;

    public override void Write(char value) => Write(value.ToString());

    public override void Write(string? value)
    {
        onWrite(value!);
        Writes.Add(value!);
    }
}
