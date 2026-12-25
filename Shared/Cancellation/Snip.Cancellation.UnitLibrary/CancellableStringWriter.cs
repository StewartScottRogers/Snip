namespace Snip.Cancellation;

/// <summary>Holds text, and stops the run that writes it when the run is cancelled. So work that does nothing else for long but write, such as laying out a table, stops too.</summary>
/// <param name="cancellation">The run's cancellation.</param>
public sealed class CancellableStringWriter(CancellationToken cancellation) : StringWriter
{
    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override void Write(char value)
    {
        cancellation.ThrowIfCancellationRequested();
        base.Write(value);
    }

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override void Write(char[] buffer, int index, int count)
    {
        cancellation.ThrowIfCancellationRequested();
        base.Write(buffer, index, count);
    }

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override void Write(ReadOnlySpan<char> buffer)
    {
        cancellation.ThrowIfCancellationRequested();
        base.Write(buffer);
    }

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override void Write(string? value)
    {
        cancellation.ThrowIfCancellationRequested();
        base.Write(value);
    }
}
