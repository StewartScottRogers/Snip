using System.Runtime.CompilerServices;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// <c>change-preview-window(LAYOUT|LAYOUT|...)</c>: each run applies the next layout, round and round. Every bound
/// action keeps its own place, through <c>unbind</c> and <c>rebind</c> too; the same text bound to two keys has two
/// places (measured).
/// </summary>
internal sealed class FzfChangePreviewWindowAction() : FzfPreviewAction("change-preview-window")
{
    // By instance, not by the record's value, which two keys can share.
    private readonly ConditionalWeakTable<FzfBoundAction, Queue<string>> layoutsLeft = [];

    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action)
    {
        Queue<string> layouts = layoutsLeft.GetValue(action, bound => new Queue<string>(bound.Argument!.Split('|')));
        string next = layouts.Dequeue();
        layouts.Enqueue(next);
        preview.ChangeLayout(next);
    }
}
