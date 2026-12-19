namespace Snip.Fzf.Actions.Selection;

/// <summary>Takes the request of an accept or abort action; the finder ends with it once the round is over.</summary>
public interface IFzfExitRequests
{
    /// <summary>Asks the finder to end as <paramref name="request"/> says.</summary>
    /// <param name="request">What to print and the exit code.</param>
    void RequestExit(FzfExitRequest request);
}
