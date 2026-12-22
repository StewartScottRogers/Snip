using System.Collections.Concurrent;
using Snip.Fzf.Terminal.Input;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>
/// The process's controlling terminal. Opening it leaves its mode alone, so that Ctrl-C still ends a process that waits before it
/// shows anything; it is in raw mode from <see cref="EnterRawMode"/> until the scope or the terminal is disposed. Input is read
/// only while <see cref="ReadEventAsync"/> waits, so a command run after the scope gets every key typed to it, provided no read is pending. One read at a time.
/// </summary>
public sealed class ControllingTerminal : IFzfTerminal, IDisposable
{
    /// <summary>The longest one read waits, and so how late a cancellation or a resize is noticed.</summary>
    internal static readonly TimeSpan LongestRead = TimeSpan.FromMilliseconds(50);

    private readonly ITerminalDevice device;
    private readonly FzfInputDecoder decoder;
    private readonly ConcurrentQueue<FzfTerminalEvent> events = new();
    private readonly Lock modeGate = new();
    private readonly Lock readGate = new();
    private readonly Lock sizeGate = new();
    private readonly IDisposable sizeWatch;
    private readonly IDisposable exitWatch;
    private bool isRaw;
    private bool wasRaw;
    private volatile bool isClosed;

    private ControllingTerminal(
        ITerminalDevice device,
        Func<Action, Func<bool>, IDisposable> watchExit,
        TerminalColourDepth colourDepth,
        Func<string, string?> readEnvironmentVariable,
        TimeProvider timeProvider)
    {
        this.device = device;
        ColourDepth = colourDepth;
        decoder = new FzfInputDecoder(timeProvider, FzfInputDecoder.EscapeDelayFrom(readEnvironmentVariable("ESCDELAY")));
        Size = device.ReadSize() ?? DefaultTerminalSize.From(readEnvironmentVariable);
        sizeWatch = device.WatchSize(CheckSize);
        exitWatch = watchExit(RestoreMode, LeavesInterruptToCommand);
    }

    /// <inheritdoc/>
    public TerminalSize Size { get; private set; }

    /// <inheritdoc/>
    public TerminalColourDepth ColourDepth { get; }

    /// <summary>Opens a device, leaving its mode as it is.</summary>
    /// <param name="openDevice">Opens the platform's terminal; an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> means there is none.</param>
    /// <param name="watchExit">
    /// Calls its first argument when the process is about to end, and asks its second on an interrupt whether to
    /// ignore it, until the result is disposed.
    /// </param>
    /// <param name="colourDepth">Finds the colour depth; called only once the device is open.</param>
    /// <param name="readEnvironmentVariable">Reads <c>ESCDELAY</c>, <c>COLUMNS</c> and <c>LINES</c>.</param>
    /// <param name="timeProvider">The clock of the escape delay.</param>
    /// <returns>The opened terminal, or why there is none.</returns>
    internal static FzfTerminalOpening Open(
        Func<ITerminalDevice> openDevice,
        Func<Action, Func<bool>, IDisposable> watchExit,
        Func<TerminalColourDepth> colourDepth,
        Func<string, string?> readEnvironmentVariable,
        TimeProvider timeProvider)
    {
        try
        {
            return new FzfTerminalOpened(new ControllingTerminal(openDevice(), watchExit, colourDepth(), readEnvironmentVariable, timeProvider));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new FzfTerminalUnavailable(exception.Message);
        }
    }

    /// <inheritdoc/>
    /// <exception cref="IOException">The terminal is gone.</exception>
    /// <exception cref="ObjectDisposedException">The terminal was disposed.</exception>
    public async ValueTask<FzfTerminalEvent> ReadEventAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ObjectDisposedException.ThrowIf(isClosed, this);

            // As fzf, a key is not returned while an Escape read after it still waits for the rest of its sequence:
            // a caller slow to come back would make it look like an Escape alone.
            if (decoder.TimeUntilExpiry is null && events.TryDequeue(out FzfTerminalEvent? next))
            {
                return next;
            }

            // Not cancelled part-way, so no key already read is lost; it waits LongestRead at most.
            await Task.Run(ReadInput, CancellationToken.None).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ObjectDisposedException.ThrowIf(isClosed, this);
        device.Write(bytes.Span);
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Puts the terminal in raw mode if it is not. Disposing the scope restores the mode the
    /// terminal had before it was opened, so that a command can run on it; enter raw mode again afterwards.
    /// </summary>
    /// <returns>The raw mode scope.</returns>
    /// <exception cref="IOException">The terminal refused raw mode.</exception>
    /// <exception cref="ObjectDisposedException">The terminal was disposed.</exception>
    public IDisposable EnterRawMode()
    {
        SetRawMode();
        return new RawModeScope(this);
    }

    /// <summary>Restores the terminal's mode, if a scope has not already, and closes it.</summary>
    public void Dispose()
    {
        lock (modeGate)
        {
            if (isClosed)
            {
                return;
            }

            isClosed = true;
        }

        RestoreMode();
        sizeWatch.Dispose();
        exitWatch.Dispose();
        lock (readGate)
        {
            lock (sizeGate)
            {
                device.Dispose();
            }
        }
    }

    private void SetRawMode()
    {
        lock (modeGate)
        {
            ObjectDisposedException.ThrowIf(isClosed, this);
            if (!isRaw)
            {
                // Before the call, so that a mode only partly set is restored too.
                isRaw = true;
                wasRaw = true;
                device.EnterRawMode();
            }
        }
    }

    private void RestoreMode()
    {
        lock (modeGate)
        {
            if (isRaw)
            {
                isRaw = false;
                device.RestoreMode();
            }
        }
    }

    /// <summary>Whether an interrupt is for the command running on the terminal and not for the finder, as fzf decides it. Before the first raw mode nothing runs on the terminal.</summary>
    private bool LeavesInterruptToCommand()
    {
        lock (modeGate)
        {
            return wasRaw && !isRaw && !isClosed;
        }
    }

    private void ReadInput()
    {
        lock (readGate)
        {
            ObjectDisposedException.ThrowIf(isClosed, this);

            byte[] bytes = device.Read(decoder.TimeUntilExpiry is TimeSpan expiry && expiry < LongestRead ? expiry : LongestRead);
            foreach (FzfTerminalEvent decoded in bytes.Length > 0 ? decoder.Decode(bytes) : decoder.DecodeExpired())
            {
                events.Enqueue(decoded);
            }
        }
    }

    private void CheckSize()
    {
        lock (sizeGate)
        {
            if (!isClosed && device.ReadSize() is TerminalSize size && size != Size)
            {
                Size = size;
                events.Enqueue(new FzfResizeEvent(size));
            }
        }
    }

    private sealed class RawModeScope(ControllingTerminal terminal) : IDisposable
    {
        private bool isDisposed;

        public void Dispose()
        {
            if (!isDisposed)
            {
                isDisposed = true;
                terminal.RestoreMode();
            }
        }
    }
}
