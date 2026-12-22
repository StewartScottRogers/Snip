using Snip.Fzf.Render.Layout;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// A group of finder services that attaches itself to the loop from its own files: the preview, child processes, history,
/// or settings and mouse. Name it once with <see cref="FzfFinderPartAttribute{TPart}"/>; every member it does not override does
/// nothing. All members run on the loop, one at a time, so a part needs no locks; work of its own that ends on another
/// thread comes back through <see cref="FzfFinderWork.Post"/>.
/// </summary>
internal abstract class FzfFinderPart
{
    /// <summary>Called once, before anything runs: provides the part's services in <see cref="FzfFinderSession.Services"/> and keeps the session.</summary>
    /// <param name="session">The finder's state.</param>
    public virtual void Attach(FzfFinderSession session)
    {
    }

    /// <summary>Gives what the finder reads first in place of <see cref="FzfFinderRequest.Candidates"/>, before it shows.</summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>The candidates, or <see langword="null"/> to leave them.</returns>
    public virtual ValueTask<IFzfCandidateSource?> FirstCandidatesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IFzfCandidateSource?>(null);

    /// <summary>Called once, when the finder has taken the terminal and knows its size, before <c>start</c> is raised and anything is drawn.</summary>
    public virtual void Show()
    {
    }

    /// <summary>Offers the part a terminal event before the finder handles it.</summary>
    /// <param name="terminalEvent">The event.</param>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns><see langword="true"/> when the part handled it, so nothing else does.</returns>
    public virtual ValueTask<bool> HandleAsync(FzfTerminalEvent terminalEvent, CancellationToken cancellationToken) => ValueTask.FromResult(false);

    /// <summary>Called after each round of actions, and after new results, before the screen is drawn.</summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the part is done.</returns>
    public virtual ValueTask AfterRoundAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;

    /// <summary>Paints over a finished frame, such as the preview in its window.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">Where each section is.</param>
    public virtual void Paint(ScreenFrame frame, FzfScreenLayout layout)
    {
    }

    /// <summary>
    /// Called once when the loop has ended, whatever ended it (a key, an interrupt or a failure), after the terminal is restored and
    /// before the selection is printed or a <c>become</c> command runs: ends every child process the part still has. It must not throw.
    /// </summary>
    /// <returns>A task that ends when nothing of the part runs any more.</returns>
    public virtual ValueTask StopAsync() => ValueTask.CompletedTask;

    /// <summary>Called when the finder has ended, after the terminal is restored and the selection printed.</summary>
    /// <param name="exitCode">The exit code.</param>
    /// <returns>A task that ends when the part is done.</returns>
    public virtual ValueTask EndAsync(int exitCode) => ValueTask.CompletedTask;
}
