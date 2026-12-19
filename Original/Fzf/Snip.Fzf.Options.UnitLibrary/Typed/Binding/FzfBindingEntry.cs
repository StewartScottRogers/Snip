namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>One key name of a <c>--bind</c> expression with the action list given to it, before fzf merges it into the keymap.</summary>
/// <param name="KeyName">The key name as fzf masks it, with an escaped <c>:</c>, <c>,</c> or <c>+</c> still escaped.</param>
/// <param name="KeepsEarlierActions">Whether the action list began with <c>+</c> (or was empty), which appends to the key's earlier actions instead of replacing them.</param>
/// <param name="Actions">The actions given, in order.</param>
internal sealed record FzfBindingEntry(string KeyName, bool KeepsEarlierActions, IReadOnlyList<FzfBoundAction> Actions);
