namespace Snip.Fzf.Render.Sections;

/// <summary>Splits a <c>--header</c> or <c>--footer</c> value into its lines.</summary>
public static class FzfSectionLines
{
    /// <summary>fzf's <c>strLines</c>: the text split at each line feed, less one at its end; no lines when the option is not given.</summary>
    /// <param name="text">The option's value, or null.</param>
    /// <returns>The lines.</returns>
    public static IReadOnlyList<string> Of(string? text)
    {
        if (text is null)
        {
            return [];
        }

        return (text.EndsWith('\n') ? text[..^1] : text).Split('\n');
    }
}
