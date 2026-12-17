namespace Snip.Bat.Syntax.Highlighting;

/// <summary>The stack of scopes in effect at a point in the text, carried from line to line, as syntect's <c>ScopeStack</c>.</summary>
public sealed class ScopeStack
{
    private readonly List<string> scopes = [];
    private readonly Stack<List<string>> cleared = new();

    /// <summary>Gets the scopes in effect, outermost first.</summary>
    public IReadOnlyList<string> Scopes => scopes;

    /// <summary>Applies <paramref name="operation"/> to this stack.</summary>
    /// <param name="operation">The operation to apply.</param>
    public void Apply(ScopeStackOperation operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        operation.ApplyTo(this);
    }

    internal void Push(string scope) => scopes.Add(scope);

    internal void Pop(int count)
    {
        int popped = Math.Min(count, scopes.Count);
        scopes.RemoveRange(scopes.Count - popped, popped);
    }

    internal void Clear(int? count)
    {
        int taken = Math.Min(count ?? scopes.Count, scopes.Count);
        cleared.Push(scopes.GetRange(scopes.Count - taken, taken));
        scopes.RemoveRange(scopes.Count - taken, taken);
    }

    internal void Restore()
    {
        if (cleared.TryPop(out List<string>? restored))
        {
            scopes.AddRange(restored);
        }
    }
}
