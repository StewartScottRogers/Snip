namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>
/// One <c>--expect</c> key: the trigger it answers and the spelling fzf 0.76.0 prints when it ends the finder.
/// Measured on the pinned fzf 0.76.0: <c>--expect=RETURN</c> then Enter prints <c>RETURN</c>, and
/// <c>--expect=ctrl-m --expect=return</c> then Enter prints <c>return</c>, the last spelling given for the event.
/// </summary>
/// <param name="Trigger">The key's trigger, by its one spelling, as <see cref="FzfBindings.Expect"/> gives it.</param>
/// <param name="Spelling">The key as last written for that trigger, case kept: what fzf prints for it.</param>
public readonly record struct FzfExpectedKey(FzfBindingTrigger Trigger, string Spelling);
