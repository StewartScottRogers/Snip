using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Snip.Fzf.Terminal.Platform.Unix;

/// <summary>The signal a Unix terminal sends when its window changes size.</summary>
[ExcludeFromCodeCoverage(Justification = "Registers for the real SIGWINCH, which Windows does not have.")]
[UnsupportedOSPlatform("windows")]
internal static class WindowSizeSignal
{
    /// <summary>Calls <paramref name="onSignal"/> on each SIGWINCH until the result is disposed.</summary>
    public static IDisposable Watch(Action onSignal) => PosixSignalRegistration.Create(PosixSignal.SIGWINCH, _ => onSignal());
}
