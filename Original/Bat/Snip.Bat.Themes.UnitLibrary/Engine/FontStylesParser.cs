namespace Snip.Bat.Themes.Engine;

/// <summary>Reads a theme's <c>fontStyle</c> setting the way syntect does: whitespace-separated words, any unknown word failing the whole setting.</summary>
public static class FontStylesParser
{
    /// <summary>Reads a <c>fontStyle</c> setting.</summary>
    /// <param name="text">The setting's text, such as <c>bold italic</c>.</param>
    /// <param name="styles">The styles read, or <see cref="FontStyles.None"/> when the text has an unknown word.</param>
    /// <returns>Whether every word is <c>bold</c>, <c>underline</c>, <c>italic</c>, <c>normal</c> or <c>regular</c>.</returns>
    public static bool TryParse(string text, out FontStyles styles)
    {
        ArgumentNullException.ThrowIfNull(text);
        styles = FontStyles.None;
        foreach (string word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            FontStyles? style = StyleNamed(word);
            if (style is null)
            {
                styles = FontStyles.None;
                return false;
            }

            styles |= style.Value;
        }

        return true;
    }

    private static FontStyles? StyleNamed(string word) => word switch
    {
        "bold" => FontStyles.Bold,
        "underline" => FontStyles.Underline,
        "italic" => FontStyles.Italic,
        "normal" or "regular" => FontStyles.None,
        _ => null,
    };
}
