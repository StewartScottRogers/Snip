using System.Text;

namespace Snip.Bat;

/// <summary>A pipe that hands over one piece for each read, and records what had been printed when each read was made. After the pieces it ends, or waits for ever.</summary>
/// <param name="printed">Says what has been printed.</param>
/// <param name="waitsAtTheEnd">Whether a read after the last piece waits until it is cancelled.</param>
/// <param name="pieces">The pieces, one byte for each character.</param>
internal sealed class ArrivingInput(Func<string> printed, bool waitsAtTheEnd, params string[] pieces) : MemoryStream
{
    private readonly TaskCompletionSource waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int next;

    /// <inheritdoc/>
    public override bool CanSeek => false;

    /// <summary>What had been printed when each read was made.</summary>
    public List<string> PrintedAtEachRead { get; } = [];

    /// <summary>Ends once a read waits.</summary>
    public Task Waits => waiting.Task;

    /// <summary>Whether a read that waited was ended.</summary>
    public bool WaitWasEnded { get; private set; }

    /// <inheritdoc/>
    public override int Read(Span<byte> buffer)
    {
        PrintedAtEachRead.Add(printed());
        byte[] piece = next < pieces.Length ? Encoding.Latin1.GetBytes(pieces[next++]) : [];
        piece.CopyTo(buffer);
        return piece.Length;
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (next < pieces.Length || !waitsAtTheEnd)
        {
            return Read(buffer.Span);
        }

        waiting.SetResult();
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
        finally
        {
            WaitWasEnded = true;
        }
    }
}
