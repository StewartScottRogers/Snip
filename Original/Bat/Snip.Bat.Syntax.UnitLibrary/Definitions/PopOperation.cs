namespace Snip.Bat.Syntax.Definitions;

/// <summary><c>pop</c>: contexts come off the top of the stack.</summary>
/// <param name="Count">How many contexts are popped: 1 for <c>pop: true</c>, or the number given.</param>
public sealed record PopOperation(int Count) : MatchOperation;
