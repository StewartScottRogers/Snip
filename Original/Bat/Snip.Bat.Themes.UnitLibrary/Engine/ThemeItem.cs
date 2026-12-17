namespace Snip.Bat.Themes.Engine;

/// <summary>One scoped entry of a theme's <c>settings</c> array.</summary>
/// <param name="Scope">The selectors the entry applies to.</param>
/// <param name="Style">What the entry sets.</param>
public sealed record ThemeItem(ScopeSelectors Scope, StyleModifier Style);
