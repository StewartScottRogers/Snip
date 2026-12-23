using Snip.TerminalDevices;

namespace Snip.Bat.ColourSchemes;

/// <summary>The process's terminal, as the question about its colour scheme needs it.</summary>
internal interface IBatTerminal
{
    /// <summary>Gets a value indicating whether standard input, output or error is a terminal. With none of them bat does not ask.</summary>
    bool HasStandardStream { get; }

    /// <summary>Opens the terminal.</summary>
    /// <returns>The device.</returns>
    /// <exception cref="IOException">There is no terminal.</exception>
    /// <exception cref="UnauthorizedAccessException">The terminal may not be opened.</exception>
    ITerminalDevice Open();

    /// <summary>Calls back before the process ends, until the result is disposed.</summary>
    /// <param name="beforeExit">What to do; it may be called more than once.</param>
    /// <returns>The watch.</returns>
    IDisposable WatchExit(Action beforeExit);

    /// <summary>Counts the bytes of input waiting to be read, on a platform that may not let typed input be put back.</summary>
    /// <returns>The number, or <see langword="null"/> where <see cref="TypeAgain"/> always works, so input may be read freely.</returns>
    /// <exception cref="IOException">The terminal is gone.</exception>
    int? CountUnread();

    /// <summary>Waits.</summary>
    /// <param name="time">How long.</param>
    void Pause(TimeSpan time);

    /// <summary>Puts typed input back, for whichever program reads the terminal next, as far as the platform allows.</summary>
    /// <param name="typed">What the user typed, as UTF-8 and VT key sequences.</param>
    void TypeAgain(byte[] typed);
}
