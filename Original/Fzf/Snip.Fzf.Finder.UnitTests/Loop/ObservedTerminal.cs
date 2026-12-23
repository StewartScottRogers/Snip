using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Finder.Loop;

/// <summary>A scripted terminal that shows what is written to it, so a test can wait for a screen instead of sleeping.</summary>
internal sealed class ObservedTerminal(TerminalSize size) : IFzfTerminal
{
    private readonly Lock gate = new();
    private readonly List<(Func<AnsiScreen, bool> Shows, TaskCompletionSource Seen)> waiters = [];
    private readonly List<(int Events, TaskCompletionSource Handled)> readWaiters = [];
    private readonly Queue<FzfTerminalEvent> startupAnswers = [];
    private int readsAsked;
    private AnsiScreen screen = new(size);

    public ScriptedTerminal Script { get; } = new(size, TerminalColourDepth.Extended256);

    public TerminalSize Size => Script.Size;

    public TerminalColourDepth ColourDepth => Script.ColourDepth;

    /// <summary>
    /// Gets or sets what is read next once a full-screen finder has asked its startup queries: by default the two cursor positions, and
    /// nothing about paste mode. These reads are not counted by <see cref="WhenReadAsync"/>.
    /// </summary>
    public IReadOnlyList<FzfTerminalEvent> FullScreenAnswers { get; set; } = [new FzfCursorPositionEvent(0, 0), new FzfCursorPositionEvent(0, 0)];

    /// <summary>Gets or sets what the next read throws in place of an event.</summary>
    public Exception? ReadFailure { get; set; }

    /// <summary>Gets or sets what the next write throws.</summary>
    public Exception? WriteFailure { get; set; }

    public async ValueTask<FzfTerminalEvent> ReadEventAsync(CancellationToken cancellationToken)
    {
        if (ReadFailure is not null)
        {
            throw ReadFailure;
        }

        lock (gate)
        {
            if (startupAnswers.TryDequeue(out FzfTerminalEvent? answer))
            {
                return answer;
            }

            // The finder asks for the next event only once it has handled the last.
            readsAsked++;
            readWaiters.Where(waiter => readsAsked > waiter.Events).ToList().ForEach(waiter => waiter.Handled.TrySetResult());
        }

        return await Script.ReadEventAsync(cancellationToken);
    }

    /// <summary>Waits until the finder has handled as many events.</summary>
    public async Task WhenReadAsync(int events)
    {
        TaskCompletionSource handled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (gate)
        {
            readWaiters.Add((events, handled));
            if (readsAsked > events)
            {
                handled.SetResult();
            }
        }

        await handled.Task.WaitAsync(FinderRun.Patience);
    }

    public async ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
    {
        if (WriteFailure is not null)
        {
            throw WriteFailure;
        }

        await Script.WriteAsync(bytes, cancellationToken);
        lock (gate)
        {
            screen.Write(bytes.Span);
            if (screen.IsAlternateScreenActive && bytes.Span.IndexOf("\u001b[?2004$p"u8) >= 0)
            {
                FullScreenAnswers.ToList().ForEach(startupAnswers.Enqueue);
            }

            foreach ((Func<AnsiScreen, bool> _, TaskCompletionSource seen) in waiters.Where(waiter => waiter.Shows(screen)))
            {
                seen.TrySetResult();
            }
        }
    }

    public IDisposable EnterRawMode() => Script.EnterRawMode();

    /// <summary>Resizes the terminal, which then shows an empty screen until the finder draws.</summary>
    public void Resize(TerminalSize newSize)
    {
        lock (gate)
        {
            screen = new AnsiScreen(newSize);
            if (Script.IsRawMode)
            {
                screen.Write("\u001b[?1049h"u8);
            }
        }

        Script.RaiseResize(newSize);
    }

    /// <summary>Waits until the screen shows what <paramref name="shows"/> asks for.</summary>
    public async Task SeesAsync(Func<AnsiScreen, bool> shows)
    {
        try
        {
            await WhenShownAsync(shows).WaitAsync(FinderRun.Patience);
        }
        catch (TimeoutException)
        {
            Assert.Fail($"The screen never showed what was asked for:\n{Read(shown => shown.Frame.ToString())}");
        }
    }

    /// <summary>Reads something off the screen.</summary>
    public TValue Read<TValue>(Func<AnsiScreen, TValue> read)
    {
        lock (gate)
        {
            return read(screen);
        }
    }

    private Task WhenShownAsync(Func<AnsiScreen, bool> shows)
    {
        lock (gate)
        {
            if (shows(screen))
            {
                return Task.CompletedTask;
            }

            TaskCompletionSource seen = new(TaskCreationOptions.RunContinuationsAsynchronously);
            waiters.Add((shows, seen));
            return seen.Task;
        }
    }
}
