namespace Snip.Fzf.Render.Layout;

/// <summary>An inline section waiting for its place inside the list's border, fzf 0.76.0's <c>inlineSlot</c>.</summary>
/// <param name="Role">Which section it is.</param>
/// <param name="ContentLines">The lines it shows; zero when the list's border has no room left for it.</param>
internal sealed record FzfInlineSlot(FzfInlineRole Role, int ContentLines);
