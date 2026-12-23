namespace Snip.Fzf.Render.Layout;

/// <summary>An inline section at its place inside the list's border.</summary>
/// <param name="Role">Which section it is.</param>
/// <param name="Section">Its lines, and its rectangle with the separator line; no lines when the list's border has no room left for it.</param>
/// <param name="OnTop">Whether it is above the list, its separator line below its lines, rather than the other way round.</param>
/// <param name="IsOutermost">Whether it is the one next to the list's border line, also when it has no lines.</param>
internal sealed record FzfInlineSection(FzfInlineRole Role, FzfSection Section, bool OnTop, bool IsOutermost);
