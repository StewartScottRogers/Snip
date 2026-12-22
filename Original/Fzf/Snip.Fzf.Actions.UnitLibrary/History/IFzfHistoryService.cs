namespace Snip.Fzf.Actions.History;

/// <summary>
/// The <c>--history</c> entries as <c>prev-history</c> and <c>next-history</c> walk them (fzf 0.76.0's
/// <c>src/history.go</c>), the query being typed last. Each step first keeps the query under the entry it leaves, so
/// walking back to that entry finds the edit; edits are not written to the file.
/// </summary>
public interface IFzfHistoryService
{
    /// <summary>Steps to the entry before, staying on the oldest.</summary>
    /// <param name="query">The query now, kept under the entry being left.</param>
    /// <returns>The entry stepped to, or <see langword="null"/> without <c>--history</c>.</returns>
    string? StepBack(string query);

    /// <summary>Steps to the entry after, staying on the last, which is the query typed before walking.</summary>
    /// <param name="query">The query now, kept under the entry being left.</param>
    /// <returns>The entry stepped to, or <see langword="null"/> without <c>--history</c>.</returns>
    string? StepForward(string query);
}
