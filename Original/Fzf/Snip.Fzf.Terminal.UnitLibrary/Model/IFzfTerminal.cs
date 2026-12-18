namespace Snip.Fzf.Terminal.Model;

/// <summary>
/// The controlling terminal the interactive finder draws on and reads keys from: the one seam between the
/// pure finder and the real console (ADR-0161). Units drive <see cref="ScriptedTerminal"/>.
/// </summary>
public interface IFzfTerminal
{
    /// <summary>The terminal's size now; a change is also announced by a <see cref="FzfResizeEvent"/>.</summary>
    TerminalSize Size { get; }

    /// <summary>How many colours the terminal shows; <see cref="TerminalColourDepth.None"/> when it shows none.</summary>
    TerminalColourDepth ColourDepth { get; }

    /// <summary>Waits for and returns the next event: a key, a mouse action, a resize, a cursor position report or pasted text.</summary>
    /// <param name="cancellationToken">Cancels the wait, which then throws <see cref="OperationCanceledException"/>.</param>
    /// <returns>The next event, in the order the terminal delivered it.</returns>
    ValueTask<FzfTerminalEvent> ReadEventAsync(CancellationToken cancellationToken);

    /// <summary>Writes bytes (text and escape sequences) to the terminal.</summary>
    /// <param name="bytes">The bytes to write, as they are.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the bytes are written.</returns>
    ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken);

    /// <summary>Puts the terminal in raw mode (no echo, no line buffering) until the returned scope is disposed, which restores the mode it had.</summary>
    /// <returns>The raw mode scope; dispose it to leave raw mode.</returns>
    IDisposable EnterRawMode();
}
