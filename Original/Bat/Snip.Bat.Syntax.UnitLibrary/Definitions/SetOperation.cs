namespace Snip.Bat.Syntax.Definitions;

/// <summary><c>set</c>: the current context is popped and the contexts pushed in its place.</summary>
/// <param name="Contexts">The contexts pushed, in the order written.</param>
public sealed record SetOperation(IReadOnlyList<ContextReference> Contexts) : MatchOperation;
