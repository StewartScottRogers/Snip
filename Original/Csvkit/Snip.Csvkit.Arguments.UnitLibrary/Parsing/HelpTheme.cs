namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// CPython 3.14's <c>_colorize.Argparse</c> theme (Lib/_colorize.py lines 159-172), or its
/// colourless twin, with <c>decolor</c>.
/// </summary>
internal sealed record HelpTheme(
    string Usage,
    string Prog,
    string Heading,
    string SummaryLongOption,
    string SummaryShortOption,
    string SummaryLabel,
    string SummaryAction,
    string LongOption,
    string ShortOption,
    string Label,
    string Action,
    string Reset)
{
    internal static HelpTheme Coloured { get; } = new(
        "\u001b[1;34m", "\u001b[1;35m", "\u001b[1;34m", "\u001b[36m", "\u001b[32m", "\u001b[33m",
        "\u001b[32m", "\u001b[1;36m", "\u001b[1;32m", "\u001b[1;33m", "\u001b[1;32m", "\u001b[0m");

    internal static HelpTheme Plain { get; } = new(
        string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
        string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);

    /// <summary>
    /// <c>_colorize.decolor</c> when coloured; the identity otherwise, as argparse uses.
    /// </summary>
    internal string Decolor(string text)
    {
        if (ReferenceEquals(this, Plain))
        {
            return text;
        }

        foreach (string code in new[] { Usage, Prog, SummaryLongOption, SummaryShortOption, SummaryLabel, LongOption, ShortOption, Label, Reset })
        {
            text = text.Replace(code, string.Empty, StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>
    /// <c>_colorize.can_colorize</c> for standard output (Lib/_colorize.py lines 275-317), on a
    /// console that supports virtual terminal sequences.
    /// </summary>
    internal static HelpTheme For(ArgumentParserConsole console)
    {
        string? pythonColors = console.ReadEnvironmentVariable("PYTHON_COLORS");
        bool colour = pythonColors is "0" or "1" ? pythonColors == "1" : CanColorizeWithoutPythonColors(console);
        return colour ? Coloured : Plain;
    }

    private static bool CanColorizeWithoutPythonColors(ArgumentParserConsole console)
    {
        Func<string, string?> read = console.ReadEnvironmentVariable;
        if (!string.IsNullOrEmpty(read("NO_COLOR")))
        {
            return false;
        }

        return !string.IsNullOrEmpty(read("FORCE_COLOR")) || (read("TERM") != "dumb" && console.StandardOutputIsTerminal);
    }
}
