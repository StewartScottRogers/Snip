using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>An open terminal of one platform, as <see cref="ControllingTerminal"/> uses it. Its mode when opened is the one restored.</summary>
internal interface ITerminalDevice : IDisposable
{
    /// <summary>Turns off echo, line buffering and signal keys, and makes input arrive as VT sequences.</summary>
    /// <exception cref="IOException">The terminal refused the mode.</exception>
    void EnterRawMode();

    /// <summary>Restores the mode the terminal had when it was opened. A refusal is ignored: nothing more can be done.</summary>
    void RestoreMode();

    /// <summary>The terminal's size now, or null when it does not say.</summary>
    TerminalSize? ReadSize();

    /// <summary>Waits up to <paramref name="timeout"/> for input and returns it as UTF-8 bytes; empty when none came.</summary>
    /// <exception cref="IOException">The terminal is gone.</exception>
    byte[] Read(TimeSpan timeout);

    /// <summary>Writes UTF-8 text and escape sequences to the terminal.</summary>
    void Write(ReadOnlySpan<byte> bytes);

    /// <summary>Calls <paramref name="sizeMayHaveChanged"/> whenever the size may have changed, until the result is disposed.</summary>
    IDisposable WatchSize(Action sizeMayHaveChanged);
}
