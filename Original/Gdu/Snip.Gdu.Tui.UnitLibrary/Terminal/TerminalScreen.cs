using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.TerminalDevices;

namespace Snip.Gdu.Tui.Terminal;

/// <summary>
/// The terminal while the UI has it: the alternate screen in raw mode, given back when disposed or when the process ends.
/// Off Windows it keeps the signals that would end the process for the UI to end by (<see cref="TryTakeSignal"/>).
/// </summary>
internal sealed class TerminalScreen : IDisposable
{
    /// <summary>The longest one read waits, and so how late a finished scan or a resize is noticed.</summary>
    internal static readonly TimeSpan LongestRead = TimeSpan.FromMilliseconds(50);

    /// <summary>How long after a program had the terminal an interrupt is still taken for that program's: it reaches this process beside the program's end, in either order.</summary>
    internal static readonly TimeSpan LateInterrupt = TimeSpan.FromSeconds(1);

    private readonly ITerminalDevice device;
    private readonly Func<string, string?> readVariable;
    private readonly TimeProvider clock;
    private readonly ColourDepth colours;
    private readonly Lock gate = new();
    private readonly ConcurrentQueue<bool> signalsAreInterrupts = new();
    private readonly bool isWindows;
    private readonly bool usesMouse;
    private readonly IDisposable sizeWatch;
    private readonly IDisposable exitWatch;
    private ScreenWriter writer;
    private KeyDecoder decoder = new();
    private TerminalDeviceSize size;
    private volatile bool sizeMayHaveChanged = true;
    private bool isOpen;
    private volatile bool isLent;
    private volatile bool wasLent;
    private long returned;

    /// <summary>Takes the terminal.</summary>
    /// <param name="device">The open terminal, which this closes when disposed.</param>
    /// <param name="machine">The machine it belongs to.</param>
    /// <param name="usesMouse">Whether the terminal reports the mouse while this has it (<c>--mouse</c>). It is turned off again however the terminal is given back.</param>
    /// <exception cref="IOException">The terminal refused raw mode; the device is closed.</exception>
    public TerminalScreen(ITerminalDevice device, TuiMachine machine, bool usesMouse = false)
    {
        this.device = device;
        readVariable = machine.ReadVariable;
        clock = machine.Clock;
        isWindows = machine.IsWindows;
        this.usesMouse = usesMouse;
        colours = TerminalColourDepth.From(machine.IsWindows, machine.ReadVariable);
        writer = new ScreenWriter(colours);
        sizeWatch = device.WatchSize(() => sizeMayHaveChanged = true);
        exitWatch = machine.WatchExit(GiveBack, () => isLent || IsJustBack(), KeepSignal);
        try
        {
            Take();
        }
        catch (IOException)
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Gets the terminal's size, read again only when it may have changed.</summary>
    public TerminalDeviceSize Size
    {
        get
        {
            if (sizeMayHaveChanged)
            {
                sizeMayHaveChanged = false;
                size = device.ReadSize() ?? DefaultTerminalSize.From(readVariable);
            }

            return size;
        }
    }

    /// <summary>Gets a value indicating whether the terminal could not be read or written any more, as after it was closed.</summary>
    public bool IsLost { get; private set; }

    /// <summary>Takes the oldest signal that asked the program to end and was kept, if there is one.</summary>
    /// <param name="isInterrupt">Whether it is <c>SIGINT</c>.</param>
    /// <returns>False when there is none.</returns>
    public bool TryTakeSignal(out bool isInterrupt) => signalsAreInterrupts.TryDequeue(out isInterrupt);

    /// <summary>Shows a frame.</summary>
    /// <param name="frame">The frame.</param>
    public void Show(ScreenBuffer frame)
    {
        string changes = writer.Render(frame);
        lock (gate)
        {
            if (isOpen && changes.Length > 0)
            {
                WriteUnlessLost(changes);
            }
        }
    }

    /// <summary>Waits a moment for keys.</summary>
    /// <returns>The keys pressed; none when the time is up.</returns>
    public IReadOnlyList<KeyPress> ReadKeys()
    {
        byte[] bytes;
        try
        {
            bytes = device.Read(LongestRead);
        }
        catch (IOException)
        {
            IsLost = true;
            return [];
        }

        return bytes.Length == 0 ? decoder.Expire() : decoder.Decode(bytes);
    }

    /// <summary>
    /// Gives the terminal back as it was, does something and takes it again; the next frame is drawn whole. Ctrl+C
    /// meanwhile is for the program that has the terminal, and does not end this process, even when it is noticed only
    /// after the program has ended.
    /// </summary>
    /// <param name="work">What to do meanwhile.</param>
    /// <returns>False when the terminal cannot be taken again; it stays given back.</returns>
    public bool TryGiveBackWhile(Action work)
    {
        GiveBack();
        isLent = true;
        try
        {
            work();
            Volatile.Write(ref returned, clock.GetTimestamp());
            wasLent = true;
        }
        finally
        {
            isLent = false;
        }

        try
        {
            Take();
            return true;
        }
        catch (IOException)
        {
            GiveBack();
            return false;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        GiveBack();
        sizeWatch.Dispose();
        exitWatch.Dispose();
        device.Dispose();
    }

    private bool IsJustBack() => wasLent && clock.GetElapsedTime(Volatile.Read(ref returned)) < LateInterrupt;

    private void Take()
    {
        lock (gate)
        {
            isOpen = true;
            device.EnterRawMode();
            Write(usesMouse ? ScreenWriter.Enter + ScreenWriter.MouseOn : ScreenWriter.Enter);
        }

        writer = new ScreenWriter(colours);
        decoder = new KeyDecoder();
        sizeMayHaveChanged = true;
    }

    private void GiveBack()
    {
        lock (gate)
        {
            if (isOpen)
            {
                isOpen = false;
                WriteUnlessLost(usesMouse ? ScreenWriter.MouseOff + ScreenWriter.Leave : ScreenWriter.Leave);
                device.RestoreMode();
            }
        }
    }

    // gdu takes SIGHUP, SIGINT, SIGQUIT and SIGTERM for keys and ends by itself. Windows was not measured: there they end the process.
    private bool KeepSignal(PosixSignal signal)
    {
        if (isWindows)
        {
            return false;
        }

        signalsAreInterrupts.Enqueue(signal == PosixSignal.SIGINT);
        return true;
    }

    private void WriteUnlessLost(string text)
    {
        try
        {
            Write(text);
        }
        catch (IOException)
        {
            IsLost = true;
        }
    }

    private void Write(string text) => device.Write(Encoding.UTF8.GetBytes(text));
}
