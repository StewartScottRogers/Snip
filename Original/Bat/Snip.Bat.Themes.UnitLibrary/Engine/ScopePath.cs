namespace Snip.Bat.Themes.Engine;

/// <summary>A space-separated sequence of scopes in a selector, such as <c>meta.block keyword</c>, matched against a scope stack as syntect's <c>ScopeStack::does_match</c> does.</summary>
public sealed class ScopePath
{
    private const int AtomLengthBits = 3;

    private ScopePath(IReadOnlyList<Scope> scopes) => Scopes = scopes;

    /// <summary>Gets the scopes in order, outermost first.</summary>
    public IReadOnlyList<Scope> Scopes { get; }

    /// <summary>Reads a path, splitting it on whitespace.</summary>
    /// <param name="text">The path text.</param>
    /// <returns>The path; empty when the text holds only whitespace.</returns>
    public static ScopePath Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new ScopePath([.. text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Scope.Parse)]);
    }

    /// <summary>The power with which a scope found at a depth of the stack scores: its atom count shifted three bits per level, as syntect scores it.</summary>
    /// <param name="scope">The selector's scope that matched.</param>
    /// <param name="depth">The matched scope's index in the stack, outermost 0.</param>
    /// <returns>The score.</returns>
    public static double PowerAt(Scope scope, int depth)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return scope.AtomCount * Math.Pow(2, AtomLengthBits * depth);
    }

    /// <summary>Matches the path against a scope stack: each of its scopes, in order, must be a prefix of a later scope of the stack.</summary>
    /// <param name="stack">The scope stack, outermost first.</param>
    /// <returns>The match's score, or <see langword="null"/> when the path does not match or is empty.</returns>
    public double? Match(IReadOnlyList<Scope> stack)
    {
        ArgumentNullException.ThrowIfNull(stack);
        int next = 0;
        double score = 0;
        for (int depth = 0; depth < stack.Count && next < Scopes.Count; depth++)
        {
            if (Scopes[next].IsPrefixOf(stack[depth]))
            {
                score += PowerAt(Scopes[next], depth);
                next++;
            }
        }

        return next == Scopes.Count && next > 0 ? score : null;
    }
}
