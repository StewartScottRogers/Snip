using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>
/// Draws the lines of one result. <see cref="FzfListPainter"/> asks the painters it was given in turn and uses the first
/// that <see cref="Paints"/> a result, falling back to fzf's single-line row; a painter for wrapped, multi-line or frozen
/// rows is a class of its own, given to the list painter by one line where it is built.
/// </summary>
public interface IFzfListRowPainter
{
    /// <summary>Whether this painter draws <paramref name="row"/>.</summary>
    /// <param name="row">The result to draw.</param>
    /// <returns>True when it does.</returns>
    bool Paints(FzfListRow row);

    /// <summary>Draws <paramref name="row"/> into <paramref name="frame"/>.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="row">The result to draw.</param>
    /// <returns>The list lines it took, at least 1.</returns>
    int Paint(ScreenFrame frame, FzfListRow row);
}
