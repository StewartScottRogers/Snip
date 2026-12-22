namespace Snip.Gdu.Tui.Screen;

/// <summary>Finds the terminal's <see cref="ColourDepth"/> in the environment, as tcell 2.13.10 does.</summary>
internal static class TerminalColourDepth
{
    /// <summary>
    /// No colours when <c>NO_COLOR</c> is set; otherwise <c>TCELL_TRUECOLOR</c> decides, and when it is not set every
    /// colour on Windows, or when <c>COLORTERM</c> or the terminal's name says so, and else the 256-colour palette.
    /// </summary>
    /// <param name="isWindows">Whether the terminal is the Windows console.</param>
    /// <param name="readVariable">Reads an environment variable, null when it is not set.</param>
    public static ColourDepth From(bool isWindows, Func<string, string?> readVariable)
    {
        if (!string.IsNullOrEmpty(readVariable("NO_COLOR")))
        {
            return ColourDepth.None;
        }

        return readVariable("TCELL_TRUECOLOR") switch
        {
            "disable" => ColourDepth.Palette256,
            "enable" => ColourDepth.TrueColour,
            _ => isWindows || NamesTrueColour(readVariable) ? ColourDepth.TrueColour : ColourDepth.Palette256,
        };
    }

    private static bool NamesTrueColour(Func<string, string?> readVariable) =>
        readVariable("COLORTERM") is "truecolor" or "24bit" or "24-bit"
        || readVariable("TERM") is string name && name.EndsWith("-truecolor", StringComparison.Ordinal);
}
