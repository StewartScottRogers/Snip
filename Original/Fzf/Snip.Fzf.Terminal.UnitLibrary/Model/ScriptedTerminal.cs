using System.Threading.Channels;

namespace Snip.Fzf.Terminal.Model;

/// <summary>
/// A fake <see cref="IFzfTerminal"/> that units drive: it returns the events a test queues, in order,
/// records every write with the size the terminal had, raises resizes on request and tracks raw mode.
/// Nothing here touches the console.
/// </summary>
/// <param name="size">The terminal's size to start with.</param>
/// <param name="colourDepth">The colour depth it reports.</param>
public sealed class ScriptedTerminal(TerminalSize size, TerminalColourDepth colourDepth = TerminalColourDepth.TrueColour) : IFzfTerminal
{
    private readonly Channel<FzfTerminalEvent> events = Channel.CreateUnbounded<FzfTerminalEvent>();
    private readonly List<ScriptedWrite> writes = [];
    private readonly Lock gate = new();

    /// <inheritdoc/>
    public TerminalSize Size { get; private set; } = size;

    /// <inheritdoc/>
    public TerminalColourDepth ColourDepth { get; } = colourDepth;

    /// <summary>Whether the terminal is in raw mode now.</summary>
    public bool IsRawMode { get; private set; }

    /// <summary>The writes so far, oldest first.</summary>
    public IReadOnlyList<ScriptedWrite> Writes
    {
        get
        {
            lock (gate)
            {
                return [.. writes];
            }
        }
    }

    /// <summary>Every byte written so far, in order, as one array (what <c>AnsiScreen</c> replays).</summary>
    /// <returns>The bytes.</returns>
    public byte[] WrittenBytes() => [.. Writes.SelectMany(write => write.Bytes)];

    /// <summary>Queues events for <see cref="ReadEventAsync"/> to return, in the order given.</summary>
    /// <param name="queued">The events.</param>
    public void Enqueue(params IEnumerable<FzfTerminalEvent> queued)
    {
        foreach (FzfTerminalEvent queuedEvent in queued)
        {
            events.Writer.TryWrite(queuedEvent);
        }
    }

    /// <summary>Changes the terminal's size and queues the <see cref="FzfResizeEvent"/> a real terminal would deliver.</summary>
    /// <param name="newSize">The new size.</param>
    public void RaiseResize(TerminalSize newSize)
    {
        Size = newSize;
        Enqueue(new FzfResizeEvent(newSize));
    }

    /// <inheritdoc/>
    public ValueTask<FzfTerminalEvent> ReadEventAsync(CancellationToken cancellationToken) => events.Reader.ReadAsync(cancellationToken);

    /// <inheritdoc/>
    public ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            writes.Add(new ScriptedWrite(bytes.ToArray(), Size));
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The terminal is already in raw mode.</exception>
    public IDisposable EnterRawMode()
    {
        if (IsRawMode)
        {
            throw new InvalidOperationException("The scripted terminal is already in raw mode.");
        }

        IsRawMode = true;
        return new RawModeScope(this);
    }

    private sealed class RawModeScope(ScriptedTerminal terminal) : IDisposable
    {
        public void Dispose() => terminal.IsRawMode = false;
    }
}
