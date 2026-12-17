namespace Snip.Bat.Syntax.Definitions;

/// <summary>An <c>include</c> item: the patterns of another context, tried in its place.</summary>
/// <param name="Context">The context included.</param>
/// <param name="Line">The one-based line the item starts on.</param>
public sealed record IncludePattern(ContextReference Context, int Line) : ContextPattern(Line);
