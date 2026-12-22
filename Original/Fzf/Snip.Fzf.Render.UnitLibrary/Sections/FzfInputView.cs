namespace Snip.Fzf.Render.Sections;

/// <summary>Exactly what the input line shows.</summary>
/// <param name="Query">The query.</param>
/// <param name="Cursor">The cursor's place in the query, in runes from zero.</param>
public sealed record FzfInputView(string Query, int Cursor)
{
    /// <summary>
    /// How many runes of the query were scrolled off the left in the last frame (<see cref="FzfPaintedInput.HorizontalOffset"/>),
    /// zero at first; fzf keeps it while the cursor stays in view.
    /// </summary>
    public int HorizontalOffset { get; init; }

    /// <summary>Whether search is disabled (<c>--disabled</c>), which draws the query in the <c>disabled</c> colour.</summary>
    public bool IsSearchDisabled { get; init; }

    /// <summary>Whether fzf holds input back, waiting for a tracked item or a search to finish, which dims the query.</summary>
    public bool IsBlocked { get; init; }
}
