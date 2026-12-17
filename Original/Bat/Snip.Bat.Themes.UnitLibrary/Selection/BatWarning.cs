namespace Snip.Bat.Themes.Selection;

/// <summary>Writes a warning as bat's <c>bat_warning!</c> macro does: a yellow <c>[bat warning]</c> prefix, coloured whether or not colour is on.</summary>
internal static class BatWarning
{
    /// <summary>Writes one warning line.</summary>
    /// <param name="error">Standard error.</param>
    /// <param name="message">The warning's text.</param>
    public static void Write(TextWriter error, string message) =>
        error.Write("\u001b[33m[bat warning]\u001b[0m: " + message + "\n");
}
