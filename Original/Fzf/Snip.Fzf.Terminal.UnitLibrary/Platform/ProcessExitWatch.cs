using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>Calls back when the process is about to end: at a normal exit and on the signals that end it.</summary>
[ExcludeFromCodeCoverage(Justification = "Registers for the real process's exit and signals; ControllingTerminalTests call its callbacks.")]
internal sealed class ProcessExitWatch : IDisposable
{
    private readonly EventHandler onProcessExit;
    private readonly List<PosixSignalRegistration> signals = [];

    private ProcessExitWatch(Action beforeExit, Func<bool> ignoresInterrupt)
    {
        onProcessExit = (_, _) => beforeExit();
        AppDomain.CurrentDomain.ProcessExit += onProcessExit;

        // .NET 10 ends the process on these without raising ProcessExit, so each needs its own handler.
        foreach (PosixSignal signal in (PosixSignal[])[PosixSignal.SIGTERM, PosixSignal.SIGHUP, PosixSignal.SIGQUIT])
        {
            signals.Add(PosixSignalRegistration.Create(signal, _ => beforeExit()));
        }

        signals.Add(PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
        {
            // Never set to false: the finder may have cancelled the default action already.
            if (ignoresInterrupt())
            {
                context.Cancel = true;
            }
            else
            {
                beforeExit();
            }
        }));
    }

    /// <summary>Starts watching.</summary>
    /// <param name="beforeExit">Called before the process ends; it may be called more than once.</param>
    /// <param name="ignoresInterrupt">Asked on an interrupt: true to go on running.</param>
    /// <returns>The watch; dispose it to stop.</returns>
    public static IDisposable Start(Action beforeExit, Func<bool> ignoresInterrupt) => new ProcessExitWatch(beforeExit, ignoresInterrupt);

    /// <inheritdoc/>
    public void Dispose()
    {
        AppDomain.CurrentDomain.ProcessExit -= onProcessExit;
        signals.ForEach(signal => signal.Dispose());
    }
}
