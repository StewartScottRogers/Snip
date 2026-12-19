namespace Snip.Eza.Render.Names.Links;

/// <summary>A resolving link's target split as eza prints it: the directory in the <c>lp</c> style, then the name in the target's own style.</summary>
/// <param name="Directory">The directory before the name as the link stores it, trailing separators and <c>.</c> trimmed, or <see langword="null"/> when there is none.</param>
/// <param name="Separator">What follows the directory: the platform's separator, or nothing when the directory is a lone root (<c>/</c>, <c>\</c>).</param>
/// <param name="Name">The last component: a name, <c>.</c>, <c>..</c> or the root.</param>
public sealed record LinkTargetParts(string? Directory, string Separator, string Name);
