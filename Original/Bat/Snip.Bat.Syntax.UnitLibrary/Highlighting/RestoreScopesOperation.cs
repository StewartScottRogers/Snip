namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Pushes back the scopes the latest <see cref="ClearScopesOperation"/> set aside.</summary>
public sealed record RestoreScopesOperation : ScopeStackOperation
{
    /// <summary>The one restore operation.</summary>
    public static RestoreScopesOperation Instance { get; } = new();

    /// <inheritdoc/>
    internal override void ApplyTo(ScopeStack stack) => stack.Restore();
}
