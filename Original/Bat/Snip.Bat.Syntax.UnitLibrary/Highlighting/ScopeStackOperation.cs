namespace Snip.Bat.Syntax.Highlighting;

/// <summary>One change to a scope stack, as syntect's <c>ScopeStackOp</c>.</summary>
public abstract record ScopeStackOperation
{
    /// <summary>Applies this change to <paramref name="stack"/>.</summary>
    /// <param name="stack">The stack to change.</param>
    internal abstract void ApplyTo(ScopeStack stack);
}
