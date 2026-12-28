using System.Runtime.InteropServices;

namespace Snip.Gdu.Tui;

/// <summary>A <see cref="TuiMachine"/> with a <see cref="FakeTerminalDevice"/> and no other programs, whose work beside the UI waits for the test.</summary>
internal sealed class FakeMachine
{
    private readonly Queue<Task> workBeside = [];

    public FakeTerminalDevice Device { get; } = new();

    public ManualClock Clock { get; } = new();

    public FakeChildProcesses ChildProcesses { get; } = new();

    public Dictionary<string, string> Variables { get; } = [];

    public List<string> WorkingDirectories { get; } = [];

    /// <summary>Gives the directory the process is in before it moves.</summary>
    public Func<string> ReadStartDirectory { get; set; } = () => "/start";

    /// <summary>A directory the process cannot move to.</summary>
    public string? ClosedDirectory { get; set; }

    public Action BeforeExit { get; private set; } = () => { };

    public Func<bool> IgnoresInterrupt { get; private set; } = () => true;

    /// <summary>Raises a signal that asks the process to end; false when the signal would end the process.</summary>
    public Func<PosixSignal, bool> RaiseSignal { get; private set; } = _ => false;

    public bool IsWindows { get; set; } = true;

    public TuiMachine Machine => new(
        () => Device,
        WatchExit,
        Variables.GetValueOrDefault,
        IsWindows,
        Clock,
        KeepWork,
        ChildProcesses,
        ChangeWorkingDirectory,
        ReadStartDirectory);

    /// <summary>Does the work started beside the UI so far.</summary>
    public void DoWorkBeside()
    {
        while (workBeside.TryDequeue(out Task? work))
        {
            work.RunSynchronously();
        }
    }

    private Task KeepWork(Action work)
    {
        Task kept = new(work);
        workBeside.Enqueue(kept);
        return kept;
    }

    private void ChangeWorkingDirectory(string path)
    {
        WorkingDirectories.Add(path);
        if (path == ClosedDirectory)
        {
            throw new UnauthorizedAccessException("closed");
        }
    }

    private IDisposable WatchExit(Action beforeExit, Func<bool> ignoresInterrupt, Func<PosixSignal, bool> takesSignal)
    {
        BeforeExit = beforeExit;
        IgnoresInterrupt = ignoresInterrupt;
        RaiseSignal = takesSignal;
        return new FakeTerminalDevice.Watch(() => Device.Calls.Add("stop exit watch"));
    }
}
