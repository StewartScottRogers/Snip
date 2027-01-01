using System.Text;
using Snip.Bat.ColourSchemes;
using Snip.SideEffects;
using Snip.TerminalDevices;

namespace Snip.Bat.Pager.Builtin;

/// <summary>bat's builtin pager (<c>BuiltinPager</c>, src/output.rs, which runs minus): it shows what is printed as it arrives, on a
/// thread of its own, until the user leaves it, however little there is.</summary>
/// <param name="terminal">The terminal.</param>
/// <param name="prompt">The text of the bottom row.</param>
/// <param name="cancellation">Ends the pager.</param>
internal sealed class BuiltinPager(IBatTerminal terminal, string prompt, CancellationToken cancellation)
{
    private static readonly TimeSpan ReadWait = TimeSpan.FromMilliseconds(50);

    /// <summary>Pages what <paramref name="print"/> writes.</summary>
    /// <param name="print">Prints, on another thread. Once the user has left, its writes fail and it is not waited for. A runtime
    /// error it stops at is not reported, as bat's is not: bat's process ends inside the pager (src/output.rs).</param>
    /// <returns><see langword="false"/> when there is no terminal to open, and nothing was printed.</returns>
    /// <exception cref="SideEffectRefusedException">The terminal is refused here (ADR-0213).</exception>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public bool TryShow(Action<TextWriter> print)
    {
        SideEffectGate.ThrowIfTerminalRefused();
        ITerminalDevice? opened = TryOpen();
        if (opened is null)
        {
            return false;
        }

        using ITerminalDevice device = opened;
        PagerTerminalSession session = new(device);
        using IDisposable exitWatch = terminal.WatchExit(session.Restore);
        PagedBytes paged = new();
        try
        {
            session.Take();
            Show(device, session, paged, print);
        }
        finally
        {
            paged.Refuse();
            session.Restore();
        }

        return true;
    }

    // Throws what stopped the printing, unless it is what bat drops: a runtime error, or the write to the pager that has quit.
    private static void ThrowUnexpected(Task printer) =>
        (printer.Exception?.InnerException is null or BatErrorException or IOException ? Task.CompletedTask : printer).GetAwaiter().GetResult();
    private ITerminalDevice? TryOpen()
    {
        try
        {
            return terminal.Open();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void Show(ITerminalDevice device, PagerTerminalSession session, PagedBytes paged, Action<TextWriter> print)
    {
        int sizeMayHaveChanged = 1;
        using IDisposable sizeWatch = device.WatchSize(() => Volatile.Write(ref sizeMayHaveChanged, 1));
        StreamWriter writer = new(paged, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { AutoFlush = true };
        Task printer = Task.Factory.StartNew(() => print(writer), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        PagerView view = new(prompt);
        PagerKeyReader keys = new();
        string drawn = string.Empty;
        while (!view.HasQuit)
        {
            cancellation.ThrowIfCancellationRequested();
            ThrowUnexpected(printer);
            if (Interlocked.Exchange(ref sizeMayHaveChanged, 0) == 1)
            {
                Resize(device, view);
            }

            view.Append(paged.Take());
            string screen = view.Draw();
            if (screen != drawn)
            {
                session.Write(drawn = screen);
            }

            PressKeys(device, keys, view);
        }
    }

    // A terminal that does not tell its size keeps the last one.
    private static void Resize(ITerminalDevice device, PagerView view)
    {
        TerminalDeviceSize? size = device.ReadSize();
        if (size.HasValue)
        {
            view.Resize(size.Value.Columns, size.Value.Rows);
        }
    }

    // A terminal that has gone ends the pager.
    private static void PressKeys(ITerminalDevice device, PagerKeyReader keys, PagerView view)
    {
        try
        {
            foreach (PagerKey key in keys.Read(device.Read(ReadWait)))
            {
                view.Press(key);
            }
        }
        catch (IOException)
        {
            view.Quit();
        }
    }
}
