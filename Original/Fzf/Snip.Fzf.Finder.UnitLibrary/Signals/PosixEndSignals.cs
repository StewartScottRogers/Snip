using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fzf.Finder.Signals;

/// <summary>SIGINT, SIGTERM and SIGHUP; on Windows .NET raises them for Ctrl-C, a shutdown and the console's closing.</summary>
[ExcludeFromCodeCoverage(Justification = "Registers for the real process's signals; FzfSignalPartTests use a fake.")]
internal sealed class PosixEndSignals : IFzfEndSignals
{
    /// <inheritdoc/>
    public IDisposable Watch(Func<bool> ignoresInterrupt, Action onEnd)
    {
        void Handle(PosixSignalContext context)
        {
            context.Cancel = true;
            if (context.Signal != PosixSignal.SIGINT || !ignoresInterrupt())
            {
                onEnd();
            }
        }

        return new Registrations([
            PosixSignalRegistration.Create(PosixSignal.SIGINT, Handle),
            PosixSignalRegistration.Create(PosixSignal.SIGTERM, Handle),
            PosixSignalRegistration.Create(PosixSignal.SIGHUP, Handle),
        ]);
    }

    private sealed class Registrations(PosixSignalRegistration[] signals) : IDisposable
    {
        public void Dispose() => Array.ForEach(signals, signal => signal.Dispose());
    }
}
