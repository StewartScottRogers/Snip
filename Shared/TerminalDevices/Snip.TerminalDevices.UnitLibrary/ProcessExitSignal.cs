using System.Runtime.InteropServices;

namespace Snip.TerminalDevices;

/// <summary>What <see cref="ProcessExitWatch"/> does about one signal.</summary>
internal static class ProcessExitSignal
{
    /// <summary>
    /// True when the process goes on: the signal is an ignored interrupt, or the program ends by itself on it. False when
    /// the process ends by the signal; <paramref name="beforeExit"/> has then been called.
    /// </summary>
    public static bool KeepsRunning(PosixSignal signal, Action beforeExit, Func<bool> ignoresInterrupt, Func<PosixSignal, bool> takesSignal)
    {
        if ((signal == PosixSignal.SIGINT && ignoresInterrupt()) || takesSignal(signal))
        {
            return true;
        }

        beforeExit();
        return false;
    }
}
