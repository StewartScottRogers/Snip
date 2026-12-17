namespace Snip.Bat.Themes.Engine;

/// <summary>A theme's global settings, the first entry of its <c>settings</c> array: every setting whose value is a colour, by name (<c>foreground</c>, <c>background</c>, <c>gutterForeground</c>, <c>lineHighlight</c> and the rest).</summary>
/// <param name="Colours">The colour settings by name; a setting that is not a colour is left out, as syntect leaves it unset.</param>
public sealed record ThemeSettings(IReadOnlyDictionary<string, ThemeColour> Colours)
{
    /// <summary>Gets the named colour setting, or <see langword="null"/> when the theme does not set it.</summary>
    /// <param name="name">The setting's name, such as <c>gutterForeground</c>.</param>
    /// <returns>The colour.</returns>
    public ThemeColour? Colour(string name) => Colours.TryGetValue(name, out ThemeColour colour) ? colour : null;
}
