using System.Globalization;
using Snip.Fd.Options;

namespace Snip.Fd.Help;

/// <summary>
/// The texts fd 10.5.2 prints instead of searching, wrapped and coloured as its environment asks (ADR-0338).
/// They are fd's own (MIT), so they describe options <c>snip find</c> may not have ported.
/// </summary>
/// <param name="programName">The program name the usage line shows.</param>
/// <param name="unix">Whether to answer as fd built for Linux and macOS, not for Windows.</param>
/// <param name="readEnvironmentVariable">Reads an environment variable, or <see langword="null"/> when it is not set.</param>
/// <param name="outputIsTerminal">Returns whether standard output is an interactive terminal.</param>
/// <param name="readTerminalWidth">Gives the width of the terminal standard output, error or input is, or <see langword="null"/> when none is one.</param>
internal sealed class FdInformationTexts(
    string programName,
    bool unix,
    Func<string, string?> readEnvironmentVariable,
    Func<bool> outputIsTerminal,
    Func<int?> readTerminalWidth)
{
    /// <summary>What <c>--version</c> prints.</summary>
    public const string Version = "fd 10.5.2\n";

    /// <summary>The widest fd wraps its help at; also the width it takes when neither a terminal nor <c>COLUMNS</c> gives one.</summary>
    private const int MaximumWidth = 98;

    /// <summary>Gives a text.</summary>
    /// <param name="information">Which text.</param>
    /// <returns>The text, ending in a line feed.</returns>
    public string For(FdInformation information) => information == FdInformation.Version
        ? Version
        : new FdHelpText(programName, information == FdInformation.LongHelp, unix, Width(), IsColoured()).Render();

    private int Width() => Math.Min(readTerminalWidth() ?? ColumnsVariable(), MaximumWidth);

    // Rust's unsigned number: digits, after one + at most.
    private int ColumnsVariable()
    {
        string columns = readEnvironmentVariable("COLUMNS") ?? string.Empty;
        string digits = columns.StartsWith('+') ? columns[1..] : columns;
        return ulong.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out ulong width)
            ? (int)Math.Min(width, MaximumWidth)
            : MaximumWidth;
    }

    /// <summary>Decides as clap does, which knows nothing of fd's <c>--color</c>: the first variable that says something wins.</summary>
    private bool IsColoured() => !HasValue("NO_COLOR") && (HasValue("CLICOLOR_FORCE") || IsColouringTerminal());

    private bool HasValue(string name) => !string.IsNullOrEmpty(readEnvironmentVariable(name));

    private bool IsColouringTerminal()
    {
        string? cliColour = readEnvironmentVariable("CLICOLOR");
        return cliColour != "0"
            && outputIsTerminal()
            && (cliColour is not null || readEnvironmentVariable("CI") is not null || TerminalShowsColour());
    }

    private bool TerminalShowsColour()
    {
        string? terminal = readEnvironmentVariable("TERM");
        return terminal is null ? !unix : terminal != "dumb";
    }
}
