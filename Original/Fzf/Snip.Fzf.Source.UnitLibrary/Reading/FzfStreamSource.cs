using System.Threading.Channels;

namespace Snip.Fzf.Source.Reading;

/// <summary>
/// Reads fzf's candidates from a stream as they arrive, translated from fzf 0.76.0's <c>Reader</c>
/// (<c>src/reader.go</c>): the records go out in chunks on <see cref="Chunks"/>, for the finder to add to its items
/// (<c>FzfItemStore.AppendChunk</c>) and match before the input ends.
/// </summary>
/// <remarks>
/// A chunk goes out when it holds <see cref="FzfReadSettings.ChunkSize"/> records, or when its oldest record has waited
/// <see cref="FzfReadSettings.PublishInterval"/>, measured on the injected <see cref="TimeProvider"/> - so a record is
/// shown even while the stream is silent, as fzf's event poller does. Under <c>--sync</c> every chunk is held until
/// the stream ends. The stream is read, never disposed: its owner closes it.
/// </remarks>
/// <param name="input">The stream to read, such as standard input.</param>
/// <param name="settings">How the stream is cut into records and chunks.</param>
/// <param name="timeProvider">The clock that times how long a record waits for its chunk.</param>
public sealed class FzfStreamSource(Stream input, FzfReadSettings settings, TimeProvider timeProvider)
{
    /// <summary>How many bytes one read asks for: fzf's <c>readerBufferSize</c>.</summary>
    public const int ReadBufferSize = 64 * 1024;

    private readonly Stream input = input ?? throw new ArgumentNullException(nameof(input));
    private readonly FzfReadSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));
    private readonly TimeProvider timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    private readonly Channel<IReadOnlyList<byte[]>> chunks =
        Channel.CreateUnbounded<IReadOnlyList<byte[]>>(new UnboundedChannelOptions { SingleWriter = true });

    private readonly TaskCompletionSource endOfInput = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<IReadOnlyList<byte[]>> held = [];
    private List<byte[]> pending = [];
    private long pendingSince;
    private int started;

    /// <summary>
    /// Gets the chunks of records, in input order, each record without its delimiter. It completes once the last chunk
    /// is written; when reading is cancelled it completes with the <see cref="OperationCanceledException"/>, and when the
    /// stream fails, with that failure.
    /// </summary>
    public ChannelReader<IReadOnlyList<byte[]>> Chunks => chunks.Reader;

    /// <summary>
    /// Gets a task that completes when the stream has ended and every chunk is on <see cref="Chunks"/> - fzf's
    /// <c>EvtReadFin</c>, which <c>--select-1</c>, <c>--exit-0</c>, <c>--sync</c> and the loading spinner wait for. It
    /// is cancelled when reading is cancelled and faults when the stream fails.
    /// </summary>
    public Task EndOfInput => endOfInput.Task;

    /// <summary>Reads the stream to its end, writing its records to <see cref="Chunks"/>. Call it once.</summary>
    /// <param name="cancellationToken">Stops reading; records not yet in a chunk are dropped.</param>
    /// <returns>A task that completes when the stream has ended.</returns>
    /// <exception cref="InvalidOperationException">Reading has already started.</exception>
    public async Task ReadToEndAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref started, 1) == 1)
        {
            throw new InvalidOperationException("The stream source has already been read.");
        }

        try
        {
            await ReadRecordsAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception failure)
        {
            chunks.Writer.TryComplete(failure);
            SetEndOfInputFailed(failure);
            throw;
        }

        chunks.Writer.TryComplete();
        endOfInput.TrySetResult();
    }

    private void SetEndOfInputFailed(Exception failure)
    {
        if (failure is OperationCanceledException cancelled)
        {
            endOfInput.TrySetCanceled(cancelled.CancellationToken);
            return;
        }

        endOfInput.TrySetException(failure);
    }

    private async Task ReadRecordsAsync(CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[ReadBufferSize];
        FzfRecordSplitter splitter = new(settings.Delimiter, settings.TrimsCarriageReturn);
        List<byte[]> records = [];
        int count = await ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        while (count > 0)
        {
            splitter.Split(buffer.AsSpan(0, count), records);
            AddRecords(records);
            records.Clear();
            PublishWhenDue();
            count = await ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        }

        if (splitter.TakeLast() is byte[] last)
        {
            AddRecords([last]);
        }

        FinishPendingChunk();
        foreach (IReadOnlyList<byte[]> chunk in held)
        {
            Publish(chunk);
        }
    }

    // A read that does not finish at once races the time left for the oldest waiting record, so it is shown anyway.
    private async Task<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        ValueTask<int> read = input.ReadAsync(buffer, cancellationToken);
        if (read.IsCompleted || pending.Count == 0 || settings.HoldsUntilEnd)
        {
            return await read.ConfigureAwait(false);
        }

        Task<int> reading = read.AsTask();
        using CancellationTokenSource stopWaiting = new();
        Task waiting = Task.Delay(TimeLeft(), timeProvider, stopWaiting.Token);
        if (await Task.WhenAny(reading, waiting).ConfigureAwait(false) == waiting)
        {
            FinishPendingChunk();
        }

        await stopWaiting.CancelAsync().ConfigureAwait(false);
        return await reading.ConfigureAwait(false);
    }

    // Never negative: the clock moves on between two calls, and Task.Delay refuses a negative wait.
    private TimeSpan TimeLeft()
    {
        TimeSpan left = settings.PublishInterval - timeProvider.GetElapsedTime(pendingSince);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    private void AddRecords(List<byte[]> records)
    {
        foreach (byte[] record in records)
        {
            if (pending.Count == 0)
            {
                pendingSince = timeProvider.GetTimestamp();
            }

            pending.Add(record);
            if (pending.Count == settings.ChunkSize)
            {
                FinishPendingChunk();
            }
        }
    }

    private void PublishWhenDue()
    {
        if (pending.Count > 0 && TimeLeft() == TimeSpan.Zero)
        {
            FinishPendingChunk();
        }
    }

    private void FinishPendingChunk()
    {
        if (pending.Count == 0)
        {
            return;
        }

        List<byte[]> chunk = pending;
        pending = [];
        if (settings.HoldsUntilEnd)
        {
            held.Add(chunk);
            return;
        }

        Publish(chunk);
    }

    private void Publish(IReadOnlyList<byte[]> chunk)
    {
        chunks.Writer.TryWrite(chunk);
    }
}
