using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>The terminal was opened. Dispose this to restore the terminal's mode and close it.</summary>
/// <param name="Terminal">The terminal, already in raw mode when <see cref="FzfTerminalFactory"/> opened it.</param>
public sealed record FzfTerminalOpened(IFzfTerminal Terminal) : FzfTerminalOpening, IDisposable
{
    /// <summary>Disposes <see cref="Terminal"/> when it is disposable (<see cref="ControllingTerminal"/> is; a scripted one is not).</summary>
    public void Dispose() => (Terminal as IDisposable)?.Dispose();
}
