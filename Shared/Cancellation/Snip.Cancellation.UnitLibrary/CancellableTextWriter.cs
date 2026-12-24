using System.Text;

namespace Snip.Cancellation;

/// <summary>The run's standard output or standard error, whose reader may have stopped reading, so that a write may wait for ever.</summary>
/// <param name="output">The caller's writer, which this never closes.</param>
/// <param name="calls">The run's calls.</param>
internal sealed class CancellableTextWriter(TextWriter output, CancellableCalls calls) : TextWriter
{
    /// <inheritdoc/>
    public override Encoding Encoding => output.Encoding;

    /// <inheritdoc/>
    public override void Flush() => this.Do(output.Flush);

    /// <inheritdoc/>
    public override void Write(char value) => this.Write(value.ToString());

    /// <inheritdoc/>
    public override void Write(char[] buffer, int index, int count) => this.Write(new string(buffer, index, count));

    /// <inheritdoc/>
    public override void Write(string? value) => this.Do(() => output.Write(value));

    private void Do(Action write) =>
        calls.Call(() =>
        {
            write();
            return true;
        });
}
