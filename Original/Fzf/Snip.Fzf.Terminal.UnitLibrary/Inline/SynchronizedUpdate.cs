using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Inline;

/// <summary>Writes text the terminal shows all at once, without wrapping and with the cursor hidden meanwhile, as fzf 0.76.0's <c>flush</c> does (<c>src/tui/light.go</c>, MIT).</summary>
internal static class SynchronizedUpdate
{
    private const string Begin = "\u001b[?2026h\u001b[?7l\u001b[?25l";
    private const string End = "\u001b[?25h\u001b[?7h\u001b[?2026l";

    /// <summary>Writes <paramref name="body"/> as one update.</summary>
    /// <param name="terminal">The terminal.</param>
    /// <param name="body">The text and control sequences.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the bytes are written.</returns>
    public static ValueTask WriteAsync(IFzfTerminal terminal, string body, CancellationToken cancellationToken) =>
        terminal.WriteAsync(Encoding.UTF8.GetBytes(Begin + body + End), cancellationToken);
}
