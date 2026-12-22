using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>The <c>--bind</c> names of mouse events. fzf 0.76.0 takes Ctrl and Alt for Shift: ctrl-click is <c>shift-left-click</c>.</summary>
internal static class FzfMouseTriggers
{
    /// <summary><c>left-click</c>, or <c>right-click</c> for any other button (measured: the middle button toggles as the right does), with <c>shift-</c> when a modifier is held.</summary>
    public static FzfBindingTrigger OfPress(FzfMouseEvent mouse) =>
        Modified(mouse, mouse.Button == FzfMouseButton.Left ? "left-click" : "right-click");

    /// <summary><c>scroll-up</c> or <c>scroll-down</c>, with <c>shift-</c> when a modifier is held.</summary>
    public static FzfBindingTrigger OfListWheel(FzfMouseEvent mouse) =>
        Modified(mouse, IsUp(mouse) ? "scroll-up" : "scroll-down");

    /// <summary><c>preview-scroll-up</c> or <c>preview-scroll-down</c>, whatever modifier is held.</summary>
    public static FzfBindingTrigger OfPreviewWheel(FzfMouseEvent mouse) =>
        FzfBindingTrigger.Key(IsUp(mouse) ? "preview-scroll-up" : "preview-scroll-down");

    private static bool IsUp(FzfMouseEvent mouse) => mouse.Button == FzfMouseButton.ScrollUp;

    private static FzfBindingTrigger Modified(FzfMouseEvent mouse, string name) =>
        FzfBindingTrigger.Key(mouse.Modifiers == FzfKeyModifiers.None ? name : "shift-" + name);
}
