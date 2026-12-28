using System.Diagnostics;
using System.Text;
using Snip.Bat.ColourSchemes;
using Snip.TerminalDevices;

namespace Snip.Bat.Pager.Builtin;

/// <summary>A terminal for the builtin pager: it types each step's keys once the screen shows what the step waits for, and <c>q</c>
/// when no step is left.</summary>
internal sealed class FakePagerTerminal : IBatTerminal, ITerminalDevice
{
    private readonly Queue<(string Shown, string Keys)> steps = new();
    private readonly Stopwatch waited = Stopwatch.StartNew();
    private Action sizeChanged = () => { };

    /// <summary>What happened to the terminal, in order, screens left out.</summary>
    public List<string> Events { get; } = [];

    /// <summary>Everything written.</summary>
    public List<string> Written { get; } = [];

    public TerminalDeviceSize? Size { get; set; } = new TerminalDeviceSize(20, 4);

    public Exception? OpenFailure { get; init; }

    public Exception? EnterFailure { get; init; }

    public Exception? ReadFailure { get; init; }

    /// <summary>Whether every write fails once the screen was taken.</summary>
    public bool FailsToLeave { get; init; }

    public int Opened { get; private set; }

    public Action? BeforeExit { get; private set; }

    public string Screen => Written.LastOrDefault(text => text.StartsWith("\x1b[?2026h", StringComparison.Ordinal)) ?? string.Empty;

    public bool HasStandardStream => true;

    public int? OutputWidth => 20;

    public FakePagerTerminal Type(string shown, string keys)
    {
        steps.Enqueue((shown, keys));
        return this;
    }

    public void ResizeTo(int columns, int rows)
    {
        Size = new TerminalDeviceSize(columns, rows);
        sizeChanged();
    }

    public bool IsInput(TextReader input) => false;

    public void EnableEscapes(TextWriter output)
    {
    }

    public ITerminalDevice Open()
    {
        Opened++;
        return OpenFailure is null ? this : throw OpenFailure;
    }

    public IDisposable WatchExit(Action beforeExit)
    {
        BeforeExit = beforeExit;
        return new Watch(Events, "unwatch");
    }

    public int? CountUnread() => null;

    public void Pause(TimeSpan time)
    {
    }

    public void TypeAgain(byte[] typed)
    {
    }

    public void EnterRawMode()
    {
        Events.Add("raw");
        if (EnterFailure is not null)
        {
            throw EnterFailure;
        }
    }

    public void RestoreMode() => Events.Add("restore");

    public TerminalDeviceSize? ReadSize() => Size;

    public IDisposable WatchSize(Action sizeMayHaveChanged)
    {
        sizeChanged = sizeMayHaveChanged;
        return new Watch(Events, "unwatch size");
    }

    public byte[] Read(TimeSpan timeout)
    {
        if (ReadFailure is not null)
        {
            throw ReadFailure;
        }

        if (!steps.TryPeek(out (string Shown, string Keys) step))
        {
            return "q"u8.ToArray();
        }

        if (!Screen.Contains(step.Shown, StringComparison.Ordinal))
        {
            Assert.IsLessThan(TimeSpan.FromSeconds(60), waited.Elapsed, $"The screen never showed {step.Shown}: {Screen}");
            Thread.Yield();
            return [];
        }

        _ = steps.Dequeue();
        return Encoding.UTF8.GetBytes(step.Keys);
    }

    public void Write(ReadOnlySpan<byte> bytes)
    {
        string text = Encoding.UTF8.GetString(bytes);
        if (FailsToLeave && text.EndsWith("\x1b[?1049l", StringComparison.Ordinal))
        {
            throw new IOException("The terminal is gone.");
        }

        Written.Add(text);
    }

    public void Dispose() => Events.Add("close");

    private sealed class Watch(List<string> events, string name) : IDisposable
    {
        public void Dispose() => events.Add(name);
    }
}
