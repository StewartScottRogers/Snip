namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Pushes one scope onto the stack.</summary>
/// <param name="Scope">The scope pushed.</param>
public sealed record PushScopeOperation(string Scope) : ScopeStackOperation
{
    /// <inheritdoc/>
    internal override void ApplyTo(ScopeStack stack) => stack.Push(Scope);
}
