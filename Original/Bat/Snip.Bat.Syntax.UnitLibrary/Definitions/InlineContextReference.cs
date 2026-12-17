namespace Snip.Bat.Syntax.Definitions;

/// <summary>An anonymous context written in place as a sequence of items.</summary>
/// <param name="Context">The anonymous context.</param>
public sealed record InlineContextReference(SyntaxContext Context) : ContextReference;
