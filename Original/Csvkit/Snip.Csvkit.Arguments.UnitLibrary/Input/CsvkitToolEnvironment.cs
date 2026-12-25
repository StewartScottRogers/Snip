using Snip.Csvkit.Arguments.Parsing;
using Snip.UserSettings;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// What a csvkit tool reads from its surroundings besides its arguments and standard streams: the
/// environment, whether standard input and output are terminals, the terminal's width, and the file system
/// it opens <c>FILE</c> from.
/// </summary>
/// <param name="ReadEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when it is unset.</param>
/// <param name="StandardInputIsTerminal">Whether standard input is a terminal (<c>additional_input_expected</c>).</param>
/// <param name="StandardOutputIsTerminal">Whether standard output is a terminal, so argparse may colour help.</param>
/// <param name="TerminalColumns">The terminal's width when standard output is one, or 0 when unknown.</param>
/// <param name="OpenFile">Opens a file for reading by its path.</param>
public sealed record CsvkitToolEnvironment(
    Func<string, string?> ReadEnvironmentVariable,
    bool StandardInputIsTerminal,
    bool StandardOutputIsTerminal,
    int TerminalColumns,
    Func<string, Stream> OpenFile)
{
    /// <summary>Gets what argparse reads from these surroundings.</summary>
    public ArgumentParserConsole ParserConsole => new(ReadEnvironmentVariable, StandardOutputIsTerminal, TerminalColumns);

    /// <summary>
    /// The running process's surroundings: its environment variables, its console's redirection and the real
    /// file system. The terminal's width is left unknown (0), so argparse reads <c>COLUMNS</c> or its default.
    /// </summary>
    /// <returns>The environment.</returns>
    public static CsvkitToolEnvironment FromProcess() =>
        new(UserSettingsGate.ReadVariable, !Console.IsInputRedirected, !Console.IsOutputRedirected, 0, PythonFileOpening.OpenForReading);
}
