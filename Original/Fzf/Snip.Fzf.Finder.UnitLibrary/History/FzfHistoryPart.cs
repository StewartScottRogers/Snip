using Snip.Fzf.Actions.History;
using Snip.Fzf.Finder.History;
using Snip.Fzf.Finder.Loop;

[assembly: FzfFinderPart<FzfHistoryPart>]

namespace Snip.Fzf.Finder.History;

/// <summary>
/// fzf's <c>--history</c>: opens the file before the finder takes the terminal, lets the history actions walk it, and adds the
/// query when the finder ends other than by an abort, before anything is printed or a <c>become</c> command runs.
/// </summary>
/// <param name="files">The disk.</param>
internal sealed class FzfHistoryPart(IFzfHistoryFiles files) : FzfFinderPart
{
    private FzfFinderSession session = null!;
    private FzfHistory? history;
    private bool isShown;

    /// <summary>Creates the part over the real disk.</summary>
    public FzfHistoryPart()
        : this(new DiskHistoryFiles())
    {
    }

    /// <inheritdoc/>
    /// <exception cref="FzfHistoryException">The history file cannot be read or created.</exception>
    public override void Attach(FzfFinderSession session)
    {
        this.session = session;
        history = FzfHistory.Open(session.Options, files);
        session.Services.Provide<IFzfHistoryService>(history is null ? new FzfNoHistory() : history);
    }

    /// <inheritdoc/>
    public override void Show() => isShown = true;

    /// <inheritdoc/>
    public override ValueTask StopAsync()
    {
        // --select-1 and --exit-0 end a finder that was never shown, and fzf keeps no query of it.
        if (isShown && session.Ending.IsCompleted)
        {
            history?.Add(session.Query.Query);
        }

        return ValueTask.CompletedTask;
    }
}
