namespace Snip.Gdu.Tui;

/// <summary>A <see cref="TuiMachine"/> with a <see cref="FakeTerminalDevice"/>.</summary>
internal sealed class FakeMachine
{
    public FakeTerminalDevice Device { get; } = new();

    public ManualClock Clock { get; } = new();

    public Action BeforeExit { get; private set; } = () => { };

    public Func<bool> IgnoresInterrupt { get; private set; } = () => true;

    public TuiMachine Machine => new(() => Device, WatchExit, _ => null, IsWindows: true, Clock);

    private IDisposable WatchExit(Action beforeExit, Func<bool> ignoresInterrupt)
    {
        BeforeExit = beforeExit;
        IgnoresInterrupt = ignoresInterrupt;
        return new FakeTerminalDevice.Watch(() => Device.Calls.Add("stop exit watch"));
    }
}
