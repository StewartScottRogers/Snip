namespace Snip.Fzf.Actions.History;

/// <summary><c>prev-history</c> and its other name <c>previous-history</c>: the older history entry becomes the query.</summary>
/// <param name="name">Which of the two names this one answers to.</param>
internal sealed class FzfPreviousHistoryAction(string name) : FzfHistoryAction(name)
{
    /// <inheritdoc/>
    protected override string? Step(IFzfHistoryService history, string query) => history.StepBack(query);
}
