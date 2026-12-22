using Snip.Fzf.Actions.History;

namespace Snip.Fzf.Finder.History;

/// <summary>What the history actions get without <c>--history</c>: nothing to step to.</summary>
internal sealed class FzfNoHistory : IFzfHistoryService
{
    /// <inheritdoc/>
    public string? StepBack(string query) => null;

    /// <inheritdoc/>
    public string? StepForward(string query) => null;
}
