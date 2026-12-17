namespace Snip.Bat.Themes.Engine;

/// <summary>A style being built from theme items, each part kept with the score of the item that set it, as syntect's <c>ScoredStyle</c>.</summary>
internal sealed class ScoredStyle(ThemeStyle start)
{
    private const double StartScore = -1;

    private (double Score, ThemeColour Value) foreground = (StartScore, start.Foreground);
    private (double Score, ThemeColour Value) background = (StartScore, start.Background);
    private (double Score, FontStyles Value) fontStyle = (StartScore, start.FontStyle);

    /// <summary>Applies an item's settings: each part it sets replaces the part only when its score is strictly higher than the part's.</summary>
    /// <param name="modifier">The item's settings.</param>
    /// <param name="score">The item's match score.</param>
    public void Apply(StyleModifier modifier, double score)
    {
        Update(ref foreground, modifier.Foreground, score);
        Update(ref background, modifier.Background, score);
        Update(ref fontStyle, modifier.FontStyle, score);
    }

    /// <summary>The style built so far.</summary>
    /// <returns>The style.</returns>
    public ThemeStyle ToStyle() => new(foreground.Value, background.Value, fontStyle.Value);

    private static void Update<T>(ref (double Score, T Value) part, T? value, double score)
        where T : struct
    {
        if (value is not null && score > part.Score)
        {
            part = (score, value.Value);
        }
    }
}
