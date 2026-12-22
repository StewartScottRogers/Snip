using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary>An action that scrolls the preview's text; nothing while the window is not shown.</summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
internal abstract class FzfPreviewScrollAction(string name) : FzfPreviewAction(name)
{
    /// <inheritdoc/>
    protected sealed override void Change(FzfPreviewWindow preview, FzfBoundAction action)
    {
        if (preview.Height is int height)
        {
            preview.ScrollTo(Target(preview.Text, height));
        }
    }

    /// <summary>The offset the action scrolls to, before it is kept inside the text.</summary>
    /// <param name="text">The text and where it is scrolled to.</param>
    /// <param name="height">The window's text lines, its header lines included.</param>
    /// <returns>The offset.</returns>
    protected abstract long Target(FzfPreviewText text, int height);
}
