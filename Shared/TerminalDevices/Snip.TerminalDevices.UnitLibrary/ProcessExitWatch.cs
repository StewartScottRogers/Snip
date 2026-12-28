using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.TerminalDevices;

/// <summary>Calls back when the process is about to end: at a normal exit and on the signals that end it.</summary>
[ExcludeFromCodeCoverage(Justification = "Registers for the real process's exit and signals; ProcessExitSignalTests cover what a signal does, and its users' tests call the callbacks.")]
public sealed class ProcessExitWatch : IDisposable
{
    private readonly EventHandler onProcessExit;
    private readonly List<PosixSignalRegistration> signals = [];

    private ProcessExitWatch(Action beforeExit, Func<bool> ignoresInterrupt, Func<PosixSignal, bool> takesSignal)
    {
        onProcessExit = (_, _) => beforeExit();
        AppDomain.CurrentDomain.ProcessExit += onProcessExit;

        // .NET 10 ends the process on these without raising ProcessExit, so each needs its own handler.
        foreach (PosixSignal signal in (PosixSignal[])[PosixSignal.SIGTERM, PosixSignal.SIGHUP, PosixSignal.SIGQUIT, PosixSignal.SIGINT])
        {
            signals.Add(PosixSignalRegistration.Create(signal, context =>
            {
                // Never set to false: the program may have cancelled the default action already.
                if (ProcessExitSignal.KeepsRunning(context.Signal, beforeExit, ignoresInterrupt, takesSignal))
                {
                    context.Cancel = true;
                }
            }));
        }
    }

    /// <summary>Starts watching.</summary>
    /// <param name="beforeExit">Called before the process ends; it may be called more than once.</param>
    /// <param name="ignoresInterrupt">Asked on an interrupt: true to go on running.</param>
    /// <returns>The watch; dispose it to stop.</returns>
    public static IDisposable Start(Action beforeExit, Func<bool> ignoresInterrupt) => Start(beforeExit, ignoresInterrupt, _ => false);

    /// <summary>Starts watching, for a program that ends by itself on some signals.</summary>
    /// <param name="beforeExit">Called before the process ends; it may be called more than once.</param>
    /// <param name="ignoresInterrupt">Asked on an interrupt: true to go on running.</param>
    /// <param name="takesSignal">
    /// Given each signal that is not an ignored interrupt, on a thread of its own: true when the program ends by itself
    /// on it, so that the signal does not end the process and <paramref name="beforeExit"/> is not called.
    /// </param>
    /// <returns>The watch; dispose it to stop.</returns>
    public static IDisposable Start(Action beforeExit, Func<bool> ignoresInterrupt, Func<PosixSignal, bool> takesSignal) =>
        new ProcessExitWatch(beforeExit, ignoresInterrupt, takesSignal);

    /// <inheritdoc/>
    public void Dispose()
    {
        AppDomain.CurrentDomain.ProcessExit -= onProcessExit;
        signals.ForEach(signal => signal.Dispose());
    }
}
