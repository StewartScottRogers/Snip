using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>One result as the list draws it, with what frozen fields and raw mode need besides the plain list's <see cref="Item"/>.</summary>
/// <param name="Item">The result; its text may hold line feeds.</param>
public sealed record FzfAdvancedListItem(FzfListItem Item)
{
    /// <summary>Every field of the text, in order; read only with <c>--freeze-left</c> or <c>--freeze-right</c>.</summary>
    public IReadOnlyList<FzfItemField> Fields { get; init; } = [];

    /// <summary>Whether the query matches it; <see langword="false"/> only in raw mode, which draws it in the <c>nomatch</c> colour.</summary>
    public bool IsMatched { get; init; } = true;
}
