namespace Snip.Bat.Themes.Engine;

/// <summary>Resolves the style a theme gives a scope stack, as syntect's <c>Highlighter::style_for_stack</c>: single-scope selectors scored at each level of the stack, longest first, then every other selector against the whole stack, the strictly higher score winning each part.</summary>
public sealed class ThemeHighlighter
{
    private static readonly ThemeColour Black = new(0, 0, 0, 255);
    private static readonly ThemeColour White = new(255, 255, 255, 255);

    private readonly List<(Scope Scope, StyleModifier Style)> singleSelectors = [];
    private readonly List<(ScopeSelector Selector, StyleModifier Style)> multipleSelectors = [];

    /// <summary>Initializes a new instance of the <see cref="ThemeHighlighter"/> class.</summary>
    /// <param name="theme">The theme.</param>
    public ThemeHighlighter(Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        foreach (ThemeItem item in theme.Items)
        {
            AddSelectors(item);
        }

        singleSelectors = [.. singleSelectors.OrderByDescending(SingleScopeAtomCount)];
        DefaultStyle = new ThemeStyle(
            theme.Settings.Colour("foreground") ?? Black,
            theme.Settings.Colour("background") ?? White,
            FontStyles.None);
    }

    /// <summary>Gets the style of text no item matches: the theme's foreground (black when unset) on its background (white when unset).</summary>
    public ThemeStyle DefaultStyle { get; }

    /// <summary>Resolves the style of a scope stack.</summary>
    /// <param name="stack">The scope stack, outermost first.</param>
    /// <returns>The style.</returns>
    public ThemeStyle StyleFor(IReadOnlyList<Scope> stack)
    {
        ArgumentNullException.ThrowIfNull(stack);
        ScoredStyle style = new(DefaultStyle);
        for (int depth = 0; depth < stack.Count; depth++)
        {
            ApplySingleSelectors(style, stack[depth], depth);
        }

        foreach ((ScopeSelector selector, StyleModifier modifier) in multipleSelectors)
        {
            ApplyWhenMatched(style, modifier, selector.Match(stack));
        }

        return style.ToStyle();
    }

    private static int SingleScopeAtomCount((Scope Scope, StyleModifier Style) entry) => entry.Scope.AtomCount;

    private static void ApplyWhenMatched(ScoredStyle style, StyleModifier modifier, double? score)
    {
        if (score is not null)
        {
            style.Apply(modifier, score.Value);
        }
    }

    private void AddSelectors(ThemeItem item)
    {
        foreach (ScopeSelector selector in item.Scope.Selectors)
        {
            if (selector.SingleScope is Scope scope)
            {
                singleSelectors.Add((scope, item.Style));
            }
            else
            {
                multipleSelectors.Add((selector, item.Style));
            }
        }
    }

    private void ApplySingleSelectors(ScoredStyle style, Scope last, int depth)
    {
        foreach ((Scope scope, StyleModifier modifier) in singleSelectors)
        {
            ApplyWhenMatched(style, modifier, scope.IsPrefixOf(last) ? ScopePath.PowerAt(scope, depth) : null);
        }
    }
}
