using Snip.Fzf.Terminal.Platform;
using Snip.Fzf.Terminal.UnitTests.Input;
using Snip.TerminalDevices;

namespace Snip.Fzf.Terminal.UnitTests.Platform;

/// <summary>A device that records its calls; a read with nothing queued moves the clock on by its timeout.</summary>
internal sealed class FakeTerminalDevice(ManualClock clock) : ITerminalDevice
{
    public List<string> Calls { get; } = [];

    public List<byte> Written { get; } = [];

    public Queue<byte[]> Input { get; } = new();

    public List<TimeSpan> ReadTimeouts { get; } = [];

    public TerminalDeviceSize? SizeNow { get; set; } = new(80, 24);

    public Action RaiseSizeSignal { get; private set; } = () => { };

    /// <summary>Called at the start of each read.</summary>
    public Action OnRead { get; set; } = () => { };

    public string? RawModeRefusal { get; set; }

    public void EnterRawMode()
    {
        Calls.Add("raw");
        if (RawModeRefusal is not null)
        {
            throw new IOException(RawModeRefusal);
        }
    }

    public void RestoreMode() => Calls.Add("restore");

    public TerminalDeviceSize? ReadSize() => SizeNow;

    public byte[] Read(TimeSpan timeout)
    {
        OnRead();
        ReadTimeouts.Add(timeout);
        if (Input.TryDequeue(out byte[]? bytes))
        {
            return bytes;
        }

        clock.Advance(timeout);
        return [];
    }

    public void Write(ReadOnlySpan<byte> bytes) => Written.AddRange(bytes);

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
