namespace Snip.Bat.Themes.Engine;

/// <summary>One selector of a theme item's <c>scope</c>: a path and the paths after each <c> -</c> that exclude it.</summary>
public sealed class ScopeSelector
{
    private ScopeSelector(ScopePath path, IReadOnlyList<ScopePath> excludes)
    {
        Path = path;
        Excludes = excludes;
    }

    /// <summary>Gets the path the stack must match.</summary>
    public ScopePath Path { get; }

    /// <summary>Gets the paths any of which, matching, stops the selector matching.</summary>
    public IReadOnlyList<ScopePath> Excludes { get; }

    /// <summary>Gets the selector's one scope when it is a single scope with no exclusion, which syntect scores per stack level; otherwise <see langword="null"/>.</summary>
    public Scope? SingleScope => Path.Scopes.Count == 1 && Excludes.Count == 0 ? Path.Scopes[0] : null;

    /// <summary>Reads a selector, splitting it on <c> -</c>.</summary>
    /// <param name="text">The selector text, such as <c>string - meta</c>.</param>
    /// <returns>The selector.</returns>
    public static ScopeSelector Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ScopePath[] parts = [.. text.Split(" -").Select(ScopePath.Parse)];
        return new ScopeSelector(parts[0], parts[1..]);
    }

    /// <summary>Matches the selector against a scope stack. An empty path matches every stack with a score of 1; an empty exclusion excludes every stack.</summary>
    /// <param name="stack">The scope stack, outermost first.</param>
    /// <returns>The match's score, or <see langword="null"/> when it does not match.</returns>
    public double? Match(IReadOnlyList<Scope> stack)
    {
        ArgumentNullException.ThrowIfNull(stack);
        if (Excludes.Any(exclude => exclude.Scopes.Count == 0 || exclude.Match(stack) is not null))
        {
            return null;
        }

        return Path.Scopes.Count == 0 ? 1 : Path.Match(stack);
    }
}
