using System.Text;
using Snip.TerminalDevices;

namespace Snip.Bat.ColourSchemes;

/// <summary>A terminal that sends back what it is told to once it has been asked, a piece each read, then keeps silent.</summary>
internal sealed class FakeBatTerminal(params string[] sentBack) : IBatTerminal, ITerminalDevice
{
    private readonly Queue<string> unread = new(sentBack);
    private string? arrived;

    /// <summary>What happened to the terminal, in order.</summary>
    public List<string> Events { get; } = [];

    public ManualClock Clock { get; } = new();

    public bool HasStandardStream { get; init; } = true;

    /// <summary>The width the terminal tells, or none.</summary>
    public int? OutputWidth { get; init; } = 40;

    /// <summary>Whether standard input is a terminal.</summary>
    public bool InputIsTerminal { get; init; }

    /// <summary>How long each piece takes to come.</summary>
    public TimeSpan Delay { get; init; } = TimeSpan.FromMilliseconds(10);

    /// <summary>Whether the platform counts unread input, as Unix does. Each count then finds the next piece arrived.</summary>
    public bool CountsUnread { get; init; }

    /// <summary>What was typed before the question.</summary>
    public string TypedBefore { get; init; } = string.Empty;

    /// <summary>What opening the terminal throws.</summary>
    public Exception? OpenFailure { get; init; }

    /// <summary>Whether the console was made to act on escape sequences.</summary>
    public bool EscapesEnabled { get; private set; }

    /// <summary>What reading throws once nothing more is sent back.</summary>
    public Exception? ReadFailure { get; init; }

    public bool IsInput(TextReader input) => InputIsTerminal;

    public void EnableEscapes(TextWriter output, TextWriter error) => EscapesEnabled = true;

    public ITerminalDevice Open() => OpenFailure is null ? this : throw OpenFailure;

    public IDisposable WatchExit(Action beforeExit)
    {
        Events.Add("watch");
        return new Watch(Events);
    }

    public int? CountUnread()
    {
        if (!CountsUnread)
        {
            return null;
        }

        arrived = arrived is null ? TypedBefore : arrived + (unread.TryDequeue(out string? piece) ? piece : string.Empty);
        return Encoding.UTF8.GetByteCount(arrived);
    }

    public void Pause(TimeSpan time) => Clock.Advance(time);

    public void TypeAgain(byte[] typed) => Events.Add("type " + Encoding.UTF8.GetString(typed));

    public void EnterRawMode() => Events.Add("raw");

    public void RestoreMode() => Events.Add("restore");

    public void Write(ReadOnlySpan<byte> bytes) => Events.Add("ask " + Encoding.UTF8.GetString(bytes));

    public byte[] Read(TimeSpan timeout)
    {
        if (!string.IsNullOrEmpty(arrived))
        {
            byte[] waiting = Encoding.UTF8.GetBytes(arrived);
            arrived = string.Empty;
            return waiting;
        }

        if (unread.TryDequeue(out string? piece))
        {
            Clock.Advance(Delay);
            return Encoding.UTF8.GetBytes(piece);
        }

        Clock.Advance(timeout);
        return ReadFailure is null ? [] : throw ReadFailure;
    }

    public void Dispose() => Events.Add("close");

    public TerminalDeviceSize? ReadSize() => throw new NotSupportedException();

    public IDisposable WatchSize(Action sizeMayHaveChanged) => throw new NotSupportedException();

    private sealed class Watch(List<string> events) : IDisposable
    {
        public void Dispose() => events.Add("unwatch");
    }
}
