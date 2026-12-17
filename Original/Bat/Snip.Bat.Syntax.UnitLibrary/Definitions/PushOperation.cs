namespace Snip.Bat.Syntax.Definitions;

/// <summary><c>push</c>: the contexts go on top of the stack, the last one on top.</summary>
/// <param name="Contexts">The contexts pushed, in the order written.</param>
public sealed record PushOperation(IReadOnlyList<ContextReference> Contexts) : MatchOperation;
