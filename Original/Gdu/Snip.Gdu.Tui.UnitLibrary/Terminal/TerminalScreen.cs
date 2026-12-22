using System.Text;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.TerminalDevices;

namespace Snip.Gdu.Tui.Terminal;

/// <summary>The terminal while the UI has it: the alternate screen in raw mode, given back when disposed or when the process ends.</summary>
internal sealed class TerminalScreen : IDisposable
{
    /// <summary>The longest one read waits, and so how late a finished scan or a resize is noticed.</summary>
    internal static readonly TimeSpan LongestRead = TimeSpan.FromMilliseconds(50);

    private readonly ITerminalDevice device;
    private readonly Func<string, string?> readVariable;
    private readonly ScreenWriter writer;
    private readonly KeyDecoder decoder = new();
    private readonly Lock gate = new();
    private readonly IDisposable sizeWatch;
    private readonly IDisposable exitWatch;
    private TerminalDeviceSize size;
    private volatile bool sizeMayHaveChanged = true;
    private bool isOpen = true;

    /// <summary>Takes the terminal.</summary>
    /// <param name="device">The open terminal, which this closes when disposed.</param>
    /// <param name="machine">The machine it belongs to.</param>
    /// <exception cref="IOException">The terminal refused raw mode; the device is closed.</exception>
    public TerminalScreen(ITerminalDevice device, TuiMachine machine)
    {
        this.device = device;
        readVariable = machine.ReadVariable;
        writer = new ScreenWriter(TerminalColourDepth.From(machine.IsWindows, machine.ReadVariable));
        sizeWatch = device.WatchSize(() => sizeMayHaveChanged = true);
        exitWatch = machine.WatchExit(GiveBack, () => false);
        try
        {
            device.EnterRawMode();
            Write(ScreenWriter.Enter);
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

    /// <summary>Shows a frame.</summary>
    /// <param name="frame">The frame.</param>
    public void Show(ScreenBuffer frame)
    {
        string changes = writer.Render(frame);
        lock (gate)
        {
            if (isOpen && changes.Length > 0)
            {
                Write(changes);
            }
        }
    }

    /// <summary>Waits a moment for keys.</summary>
    /// <returns>The keys pressed; none when the time is up.</returns>
    public IReadOnlyList<KeyPress> ReadKeys()
    {
        byte[] bytes = device.Read(LongestRead);
        return bytes.Length == 0 ? decoder.Expire() : decoder.Decode(bytes);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        GiveBack();
        sizeWatch.Dispose();
        exitWatch.Dispose();
        device.Dispose();
    }

    private void GiveBack()
    {
        lock (gate)
        {
            if (isOpen)
            {
                isOpen = false;
                Write(ScreenWriter.Leave);
                device.RestoreMode();
            }
        }
    }

    private void Write(string text) => device.Write(Encoding.UTF8.GetBytes(text));
}
