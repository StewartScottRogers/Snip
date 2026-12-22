using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf;

/// <summary>
/// Stands in when there is no terminal. As in fzf 0.76.0 that is no error until the finder has to show itself, so
/// <c>--select-1</c> and <c>--exit-0</c> can still settle the outcome; then <see cref="EnterRawMode"/> fails.
/// </summary>
/// <param name="reason">fzf's words for it.</param>
internal sealed class FzfMissingTerminal(string reason) : IFzfTerminal
{
    /// <inheritdoc/>
    public TerminalSize Size => new(80, 24);

    /// <inheritdoc/>
    public TerminalColourDepth ColourDepth => TerminalColourDepth.None;

    /// <summary>Never gives an event: nothing is read before <see cref="EnterRawMode"/>.</summary>
    /// <param name="cancellationToken">Not used.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="IOException">Always.</exception>
    public ValueTask<FzfTerminalEvent> ReadEventAsync(CancellationToken cancellationToken) => throw new IOException(reason);

    /// <summary>Writes nothing: nothing is drawn before <see cref="EnterRawMode"/>.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="cancellationToken">Not used.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="IOException">Always.</exception>
    public ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) => throw new IOException(reason);

    /// <summary>Fails, which ends the finder.</summary>
    /// <returns>Nothing.</returns>
    /// <exception cref="IOException">Always.</exception>
    public IDisposable EnterRawMode() => throw new IOException(reason);
}
