namespace Snip.Bat.Syntax.Highlighting;

/// <summary>A scope stack operation and the position in the line before which it applies.</summary>
/// <param name="Index">The character index in the line the operation applies at.</param>
/// <param name="Operation">The operation.</param>
public sealed record ScopeStackChange(int Index, ScopeStackOperation Operation);
