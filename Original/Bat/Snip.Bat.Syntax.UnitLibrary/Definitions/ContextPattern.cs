namespace Snip.Bat.Syntax.Definitions;

/// <summary>One item of a context: a <see cref="MatchPattern"/> or an <see cref="IncludePattern"/>.</summary>
/// <param name="Line">The one-based line the item starts on.</param>
public abstract record ContextPattern(int Line);
