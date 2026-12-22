using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview(CMD)</c>: shows a command's output in the preview window until the next preview command runs.</summary>
internal sealed class FzfPreviewOnceAction() : FzfPreviewAction("preview")
{
    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action) => preview.ShowOnce(action.Argument!);
}
