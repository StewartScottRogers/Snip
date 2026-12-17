namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Thrown when a line cannot be parsed because a context the definition pushes or sets does not exist, as syntect's <c>UnresolvedContextReference</c>.</summary>
/// <param name="message">What failed.</param>
public sealed class SyntaxHighlightingException(string message) : Exception(message);
