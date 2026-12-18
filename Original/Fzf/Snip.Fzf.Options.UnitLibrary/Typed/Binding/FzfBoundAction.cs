namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>One action of a binding's action list, as written; what it does is the Actions part's to know.</summary>
/// <param name="Name">The action's name in lower case: <c>kill-line</c>, <c>execute</c>, <c>reload</c>.</param>
/// <param name="Argument">The action's argument exactly as written, without its delimiters, or <see langword="null"/> for an action without one.</param>
/// <param name="Form">How the argument was written.</param>
public sealed record FzfBoundAction(string Name, string? Argument, FzfActionArgumentForm Form);
