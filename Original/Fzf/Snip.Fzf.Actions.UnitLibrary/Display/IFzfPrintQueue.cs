namespace Snip.Fzf.Actions.Display;

/// <summary>
/// The lines <c>print(...)</c> has queued. When an item is accepted the finder prints them in order after the
/// <c>--print-query</c> and <c>--expect</c> lines and before the accepted items; <c>abort</c> and <c>print-query</c>
/// print none of them.
/// </summary>
public interface IFzfPrintQueue
{
    /// <summary>Queues a line, which may be empty.</summary>
    /// <param name="line">The line, without its terminator.</param>
    void Add(string line);
}
