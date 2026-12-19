using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Fixed;

/// <summary>Python's <c>str.strip()</c>: whitespace as <c>str.isspace</c> counts it removed from both ends.</summary>
internal static class PythonStrip
{
    /// <summary>Strips <paramref name="text"/>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text without its leading and trailing whitespace.</returns>
    public static string Strip(string text)
    {
        int start = 0;
        int end = text.Length;
        while (start < end && PythonStrings.IsSpace(text[start]))
        {
            start++;
        }

        while (end > start && PythonStrings.IsSpace(text[end - 1]))
        {
            end--;
        }

        return text[start..end];
    }
}
