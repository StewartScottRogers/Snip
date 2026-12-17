namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// What argparse reads from its surroundings: the environment (<c>COLUMNS</c>, <c>NO_COLOR</c>,
/// <c>FORCE_COLOR</c>, <c>PYTHON_COLORS</c>, <c>TERM</c>) and whether standard output is a terminal.
/// </summary>
/// <param name="ReadEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when it is unset.</param>
/// <param name="StandardOutputIsTerminal">Whether standard output is a terminal, so help may be coloured.</param>
/// <param name="TerminalColumns">The terminal's width when standard output is one, or 0 when unknown.</param>
public sealed record ArgumentParserConsole(
    Func<string, string?> ReadEnvironmentVariable,
    bool StandardOutputIsTerminal,
    int TerminalColumns);
