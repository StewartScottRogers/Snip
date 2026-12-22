using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;

namespace Snip.Fzf.Actions.Preview;

/// <summary>What the options say about the preview when the finder starts.</summary>
/// <param name="Command">The <c>--preview</c> command template, empty without one.</param>
/// <param name="Layout">The preview window's layout, from <see cref="FzfPreviewWindowSpec.From"/>.</param>
/// <param name="DefaultBorder">The border <c>change-preview-window(default)</c> gives, from <see cref="FzfPreviewWindowSpec.DefaultBorderFrom"/>.</param>
public sealed record FzfPreviewWindowSettings(string Command, FzfPreviewWindowSpec Layout, FzfBorderStyle DefaultBorder)
{
    /// <summary>
    /// Whether fzf has a previewer (its <c>mayTriggerPreview</c>), which the separator of a <c>next</c> preview depends
    /// on: there is a preview command, or an action bound at the start could give one (<c>preview</c>,
    /// <c>change-preview</c>, <c>transform</c>, <c>bg-transform</c>).
    /// </summary>
    /// <param name="command">The <c>--preview</c> command template.</param>
    /// <param name="keymap">The keymap the finder starts with.</param>
    /// <returns>Whether fzf has a previewer.</returns>
    public static bool NeedsPreviewer(string command, FzfKeymap keymap)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(keymap);
        return command.Length > 0
            || keymap.Triggers.SelectMany(keymap.ActionsFor).Any(action => action.Name is "preview" or "change-preview" or "transform" or "bg-transform");
    }
}
