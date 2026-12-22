using System.Text;
using Snip.TerminalDevices;

namespace Snip.Gdu.Tui;

/// <summary>A device that records its calls and text, and gives each queued input to one read.</summary>
internal sealed class FakeTerminalDevice : ITerminalDevice
{
    public List<string> Calls { get; } = [];

    public StringBuilder Written { get; } = new();

    public Queue<string> Input { get; } = new();

    public TerminalDeviceSize? SizeNow { get; set; } = new(80, 10);

    public Action RaiseSizeSignal { get; private set; } = () => { };

    public bool RefusesRawMode { get; set; }

    /// <summary>Called at the start of each read.</summary>
    public Action OnRead { get; set; } = () => { };

    public void EnterRawMode()
    {
        Calls.Add("raw");
        if (RefusesRawMode)
        {
            throw new IOException("refused");
        }
    }

    public void RestoreMode() => Calls.Add("restore");

    public TerminalDeviceSize? ReadSize()
    {
        Calls.Add("size");
        return SizeNow;
    }

    public byte[] Read(TimeSpan timeout)
    {
        OnRead();
        return Input.TryDequeue(out string? text) ? Encoding.UTF8.GetBytes(text) : [];
    }

    public void Write(ReadOnlySpan<byte> bytes) => Written.Append(Encoding.UTF8.GetString(bytes));

    public IDisposable WatchSize(Action sizeMayHaveChanged)
    {
        RaiseSizeSignal = sizeMayHaveChanged;
        return new Watch(() => Calls.Add("stop size watch"));
    }

    public void Dispose() => Calls.Add("close");

    /// <summary>Runs an action when disposed.</summary>
    internal sealed class Watch(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }
}
