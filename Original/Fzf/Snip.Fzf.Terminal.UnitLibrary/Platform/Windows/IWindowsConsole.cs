using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform.Windows;

/// <summary>The open console of a Windows process.</summary>
internal interface IWindowsConsole : IConsoleModes, IDisposable
{
    /// <summary>The size of the console's window, or null when it does not say.</summary>
    TerminalSize? ReadWindowSize();

    /// <summary>Waits up to <paramref name="timeout"/> for input and returns the key records that came, if any.</summary>
    /// <exception cref="IOException">The console is gone.</exception>
    IReadOnlyList<ConsoleKeyRecord> ReadKeys(TimeSpan timeout);

    /// <summary>Writes text and escape sequences.</summary>
    /// <exception cref="IOException">The console is gone.</exception>
    void Write(ReadOnlySpan<char> text);
}
