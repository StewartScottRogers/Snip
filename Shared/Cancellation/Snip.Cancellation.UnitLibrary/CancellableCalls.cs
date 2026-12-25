using System.Collections.Concurrent;

namespace Snip.Cancellation;

/// <summary>
/// The calls of one run that may wait for ever for something outside the process: another program at the other end of a pipe, a terminal, a
/// child process. No token reaches such a call, so each is made on a thread of its own while the run waits for it, and a run that is
/// cancelled stops waiting (ADR-0381). Of a run that nothing can cancel, every call is made where it is asked for, at no cost.
/// <para>One thread at a time may use it: the run's.</para>
/// </summary>
/// <param name="cancellation">The run's cancellation.</param>
public sealed class CancellableCalls(CancellationToken cancellation) : IDisposable
{
    private readonly HashSet<CancellableStream> openStreams = [];

    private BlockingCollection<Task>? waitingCalls;

    /// <summary>Gets the run's cancellation.</summary>
    public CancellationToken Cancellation => cancellation;

    /// <summary>
    /// Makes a call that may wait for ever. When the run is cancelled first, the call is left to end by itself; if it then still gives
    /// something that can be disposed, that is disposed.
    /// </summary>
    /// <typeparam name="T">What the call gives.</typeparam>
    /// <param name="call">The call. It may still be going on after this method has thrown.</param>
    /// <returns>What the call gave; what it throws is thrown here.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public T Call<T>(Func<T> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (!cancellation.CanBeCanceled)
        {
            return call();
        }

        cancellation.ThrowIfCancellationRequested();
        Task<T> waiting = new(call);
        this.waitingCalls ??= StartThread();
        this.waitingCalls.Add(waiting, CancellationToken.None);
        try
        {
            Task.WaitAny([waiting], cancellation);
        }
        catch (OperationCanceledException)
        {
            waiting.ContinueWith(DisposeResult, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            throw;
        }

        return waiting.GetAwaiter().GetResult();
    }

    /// <summary>Makes the reads and writes of a stream the run has opened stop when the run is cancelled, and closes the stream when the run ends, if it is still open then.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The stream to use instead, which closes it; <paramref name="stream"/> itself when nothing can cancel the run.</returns>
    public Stream Own(Stream stream)
    {
        if (!cancellation.CanBeCanceled)
        {
            return stream;
        }

        CancellableStream owned = new(stream, this, closed => this.openStreams.Remove(closed));
        this.openStreams.Add(owned);
        return owned;
    }

    /// <summary>Makes the reads of the run's standard input stop when the run is cancelled.</summary>
    /// <param name="input">The input, of which nothing has been read. It stays the caller's to close.</param>
    /// <returns>The reader to use instead; <paramref name="input"/> itself when nothing can cancel the run.</returns>
    public TextReader Watch(TextReader input)
    {
        if (!cancellation.CanBeCanceled)
        {
            return input;
        }

        return input is StreamReader reader
            ? new StreamReader(new CancellableStream(reader.BaseStream, this, null), reader.CurrentEncoding, detectEncodingFromByteOrderMarks: false)
            : new CancellableTextReader(input, this);
    }

    /// <summary>Makes the writes to the run's standard output or standard error stop when the run is cancelled.</summary>
    /// <param name="output">The writer. It stays the caller's to close.</param>
    /// <returns>The writer to use instead; <paramref name="output"/> itself when nothing can cancel the run, or when it only holds the text.</returns>
    public TextWriter Watch(TextWriter output) =>
        cancellation.CanBeCanceled && output is not StringWriter ? new CancellableTextWriter(output, this) : output;

    /// <summary>Closes the streams the run left open, and ends the thread once the call it makes, if any, has ended.</summary>
    public void Dispose()
    {
        foreach (CancellableStream stream in this.openStreams.ToArray())
        {
            stream.Dispose();
        }

        this.waitingCalls?.CompleteAdding();
    }

    private static BlockingCollection<Task> StartThread()
    {
        // Not disposed: the thread may still use it after the run.
        BlockingCollection<Task> calls = [];
        new Thread(() =>
        {
            foreach (Task call in calls.GetConsumingEnumerable())
            {
                call.RunSynchronously(TaskScheduler.Default);
            }
        })
        { IsBackground = true, Name = "snip calls that may wait" }.Start();
        return calls;
    }

    private static void DisposeResult<T>(Task<T> ended)
    {
        // Reading the exception keeps it from being reported as one that nobody looked at.
        if (ended.Exception is null && ended.Result is IDisposable result)
        {
            result.Dispose();
        }
    }
}
