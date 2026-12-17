namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Pops scopes off the top of the stack.</summary>
/// <param name="Count">How many scopes are popped.</param>
public sealed record PopScopesOperation(int Count) : ScopeStackOperation
{
    /// <inheritdoc/>
    internal override void ApplyTo(ScopeStack stack) => stack.Pop(Count);
}
