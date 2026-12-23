using System.Text;
using Snip.Gdu.Tui;
using Snip.TerminalDevices;

namespace Snip.Gdu;

/// <summary>
/// An 80 by 10 terminal that records what is written, and types its keys once the text they wait for has been shown.
/// </summary>
internal sealed class ScriptedTerminal : ITerminalDevice
{
    private readonly StringBuilder written = new();

    public string Written => written.ToString();

    public string WaitsFor { get; set; } = "Sorting";

    public string Keys { get; set; } = "q";

    public Exception? OpenFailure { get; set; }

    // The clock stands still: after a scan of three seconds the UI asks before it quits, so on a busy machine q would never end it.
    public TuiMachine Machine => new(() => OpenFailure is null ? this : throw OpenFailure, (_, _) => this, _ => null, IsWindows: true, new FixedTimeProvider(DateTimeOffset.UnixEpoch), Task.Run, null!, _ => { });

    public void EnterRawMode()
    {
    }

    public void RestoreMode()
    {
    }

    public TerminalDeviceSize? ReadSize() => new(80, 10);

    public byte[] Read(TimeSpan timeout) => Written.Contains(WaitsFor, StringComparison.Ordinal) ? Encoding.UTF8.GetBytes(Keys) : [];

    public void Write(ReadOnlySpan<byte> bytes) => written.Append(Encoding.UTF8.GetString(bytes));

    public IDisposable WatchSize(Action sizeMayHaveChanged) => this;

    public void Dispose()
    {
    }
}
