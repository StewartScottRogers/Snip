using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>One <c>--delimiter</c> field of a result's shown text, as fzf's <c>Tokenize</c> cuts it.</summary>
/// <param name="Range">The runes of the field, the delimiter that ends it included.</param>
/// <param name="DelimiterLength">
/// The runes of the delimiter at the field's end, its leading white space not counted: 0 when none ends it, and for
/// fields split at white space (no <c>--delimiter</c>).
/// </param>
public readonly record struct FzfItemField(FzfRuneRange Range, int DelimiterLength);
