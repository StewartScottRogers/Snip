namespace Snip.Bat.Decorations.Style;

/// <summary>
/// The style components bat draws, or why the style lists were refused.
/// </summary>
/// <param name="Components">The components to draw; <see cref="StyleComponent.None"/> when <paramref name="Error"/> is set.</param>
/// <param name="RuleHiddenByGrid">Whether <c>rule</c> was asked for beside <c>grid</c> and removed, which bat reports with <see cref="StyleComponentResolver.RuleHiddenByGridWarning"/>.</param>
/// <param name="Error">bat's message for an unknown style (<c>Unknown style 'x'</c>), or <see langword="null"/> when every style is known.</param>
public sealed record StyleResolution(StyleComponent Components, bool RuleHiddenByGrid, string? Error);
