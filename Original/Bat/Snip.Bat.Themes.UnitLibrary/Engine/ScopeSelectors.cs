namespace Snip.Bat.Themes.Engine;

/// <summary>A theme item's whole <c>scope</c> setting: selectors separated by <c>,</c> or <c>|</c>.</summary>
public sealed class ScopeSelectors
{
    private ScopeSelectors(IReadOnlyList<ScopeSelector> selectors) => Selectors = selectors;

    /// <summary>Gets the selectors in order.</summary>
    public IReadOnlyList<ScopeSelector> Selectors { get; }

    /// <summary>Reads a <c>scope</c> setting.</summary>
    /// <param name="text">The setting's text, such as <c>comment, string - meta</c>.</param>
    /// <returns>The selectors.</returns>
    public static ScopeSelectors Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new ScopeSelectors([.. text.Split(',', '|').Select(ScopeSelector.Parse)]);
    }

    /// <summary>Matches against a scope stack with the best score of any selector.</summary>
    /// <param name="stack">The scope stack, outermost first.</param>
    /// <returns>The best score, or <see langword="null"/> when no selector matches.</returns>
    public double? Match(IReadOnlyList<Scope> stack) => Selectors.Max(selector => selector.Match(stack));
}
