using System.Globalization;

namespace Snip.Bat.Decorations.Style;

/// <summary>
/// The width bat lays its decorations and wrapping out to: <c>--terminal-width</c> as a number, or as an
/// offset (<c>+N</c>, <c>-N</c>) from the console width, which the caller reads through a seam.
/// </summary>
public static class TerminalWidth
{
    /// <summary>The width bat's console library reports when standard output has no console, or one that does not tell its width.</summary>
    /// <param name="windows">Whether this is Windows.</param>
    /// <returns>79 on Windows and 80 elsewhere.</returns>
    public static int WithoutConsole(bool windows) => windows ? 79 : 80;

    /// <summary>
    /// Checks a <c>--terminal-width</c> value as bat's command line does.
    /// </summary>
    /// <param name="value">The option's value.</param>
    /// <returns>bat's message for a refused value (<c>must be an offset or number</c>, <c>terminal width cannot be zero</c>), or <see langword="null"/> when it is accepted.</returns>
    public static string? Validate(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int parsed))
        {
            return "must be an offset or number";
        }

        return parsed == 0 && !IsOffset(value) ? "terminal width cannot be zero" : null;
    }

    /// <summary>
    /// Resolves the width bat uses from an accepted <c>--terminal-width</c> value and the console width.
    /// </summary>
    /// <param name="value">The option's value, already accepted by <see cref="Validate"/>, or <see langword="null"/> when the option is absent.</param>
    /// <param name="consoleWidth">The width in columns of the console, or <see cref="WithoutConsole"/> when standard output has none.</param>
    /// <returns>The number itself; the console width moved by the offset, or the console width when the offset leaves nothing or does not fit 16 bits; the console width without the option.</returns>
    public static int Resolve(string? value, int consoleWidth)
    {
        if (value is null)
        {
            return consoleWidth;
        }

        if (!IsOffset(value))
        {
            return int.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }

        bool fits = short.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out short delta);
        int moved = consoleWidth + delta;
        return fits && moved > 0 ? moved : consoleWidth;
    }

    private static bool IsOffset(string value) => value.StartsWith('+') || value.StartsWith('-');
}
