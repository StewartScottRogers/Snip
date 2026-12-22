namespace Snip.Fzf.Actions.Mouse;

/// <summary>The preview window as the mouse drags it. The finder provides it; the wheel runs the <c>preview-scroll-up</c> and <c>preview-scroll-down</c> bindings instead.</summary>
public interface IFzfMousePreview
{
    /// <summary>Gets how many lines the preview has, its <c>~N</c> header lines included.</summary>
    int LineCount { get; }

    /// <summary>Gets the first line shown below the header lines, from 0.</summary>
    int Offset { get; }

    /// <summary>Scrolls by lines, positive towards the end, within the preview as <c>preview-up</c> and <c>preview-down</c> do.</summary>
    /// <param name="lines">The lines to scroll.</param>
    void ScrollBy(int lines);

    /// <summary>Shows the preview from a line on (a drag of its scroll bar).</summary>
    /// <param name="offset">The new <see cref="Offset"/>.</param>
    /// <param name="follow">Whether the preview now follows the end of its output.</param>
    void ScrollTo(int offset, bool follow);

    /// <summary>Gives the preview window a fixed content size in place of its <c>--preview-window</c> size, and lays the screen out again.</summary>
    /// <param name="size">The content's height for a preview above or below the list, its width beside it; at least 1.</param>
    void Resize(int size);
}
