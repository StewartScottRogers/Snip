using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;

namespace Snip.Fzf;

/// <summary>
/// The finder's terminal, opened only when the finder shows itself. As in fzf 0.76.0 (measured), <c>--select-1</c> and
/// <c>--exit-0</c> then work without a terminal, and until the finder is shown Ctrl-C still ends the process.
/// </summary>
/// <param name="open">Opens the terminal, in raw mode.</param>
/// <param name="colourDepth">How many colours it shows.</param>
/// <param name="unavailableMessage">The message of the failure when there is no terminal.</param>
internal sealed class FzfOnDemandTerminal(Func<FzfTerminalOpening> open, TerminalColourDepth colourDepth, string unavailableMessage) : IFzfTerminal, IDisposable
{
    /// <summary>The size a finder that has no terminal is laid out for before it finds that out.</summary>
    internal static readonly TerminalSize SizeWithoutTerminal = new(80, 24);

    private FzfTerminalOpened? opened;

    /// <inheritdoc/>
    /// <remarks>Before the finder has the terminal, this opens it, reads the size and gives it back in its own mode.</remarks>
    public TerminalSize Size => opened?.Terminal.Size ?? ReadSizeOnce();

    /// <inheritdoc/>
    public TerminalColourDepth ColourDepth { get; } = colourDepth;

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The terminal has not been in raw mode yet.</exception>
    public ValueTask<FzfTerminalEvent> ReadEventAsync(CancellationToken cancellationToken) => Opened.ReadEventAsync(cancellationToken);

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The terminal has not been in raw mode yet.</exception>
    public ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) => Opened.WriteAsync(bytes, cancellationToken);

    /// <inheritdoc/>
    /// <exception cref="IOException">There is no terminal; the message is fzf's.</exception>
    public IDisposable EnterRawMode()
    {
        opened ??= open() as FzfTerminalOpened ?? throw new IOException(unavailableMessage);
        return opened.Terminal.EnterRawMode();
    }

    /// <summary>Closes the terminal if it was opened.</summary>
    public void Dispose() => opened?.Dispose();

    private IFzfTerminal Opened => opened?.Terminal ?? throw new InvalidOperationException("The terminal is used before raw mode.");

    private TerminalSize ReadSizeOnce()
    {
        using FzfTerminalOpened? once = open() as FzfTerminalOpened;
        return once?.Terminal.Size ?? SizeWithoutTerminal;
    }
}
