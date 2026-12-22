namespace Snip.Fzf.Actions.History;

/// <summary><c>next-history</c>: the newer history entry, or at the end the query typed before walking, becomes the query.</summary>
internal sealed class FzfNextHistoryAction() : FzfHistoryAction("next-history")
{
    /// <inheritdoc/>
    protected override string? Step(IFzfHistoryService history, string query) => history.StepForward(query);
}
