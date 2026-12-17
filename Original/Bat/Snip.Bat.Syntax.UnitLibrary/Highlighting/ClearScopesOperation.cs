namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Sets scopes on the top of the stack aside until a <see cref="RestoreScopesOperation"/> brings them back (a context's <c>clear_scopes</c>).</summary>
/// <param name="Count">How many scopes are cleared, or <see langword="null"/> to clear them all.</param>
public sealed record ClearScopesOperation(int? Count) : ScopeStackOperation
{
    /// <inheritdoc/>
    internal override void ApplyTo(ScopeStack stack) => stack.Clear(Count);
}
