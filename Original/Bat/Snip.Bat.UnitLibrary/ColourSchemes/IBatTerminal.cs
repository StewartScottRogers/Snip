using Snip.TerminalDevices;

namespace Snip.Bat.ColourSchemes;

/// <summary>The process's terminal, as the question about its colour scheme needs it.</summary>
internal interface IBatTerminal
{
    /// <summary>Gets a value indicating whether standard input, output or error is a terminal. With none of them bat does not ask.</summary>
    bool HasStandardStream { get; }

    /// <summary>Gets the width in columns of the terminal standard output writes to, or <see langword="null"/> when it does not tell. Asked only when it is one.</summary>
    int? OutputWidth { get; }

    /// <summary>Whether a reader is the process's own standard input and that is a terminal.</summary>
    /// <param name="input">The reader.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    bool IsInput(TextReader input);

    /// <summary>
    /// Makes a Windows console act on escape sequences, when a writer is the process's own standard output and that is one. The
    /// executable does so at the first colour written to it (ADR-0450); this is for a pager's colours and for the terminal's title.
    /// </summary>
    /// <param name="output">What the command writes to.</param>
    void EnableEscapes(TextWriter output);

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
