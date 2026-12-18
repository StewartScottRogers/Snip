namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>One trigger and the actions it runs, in order, once every <c>--bind</c> has been applied.</summary>
/// <param name="Trigger">The key, event or timer.</param>
/// <param name="Actions">The actions it runs, in order; empty when a binding left it none.</param>
public sealed record FzfBinding(FzfBindingTrigger Trigger, IReadOnlyList<FzfBoundAction> Actions);
