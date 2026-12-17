namespace Snip.Ripgrep.Printer.Colours;

/// <summary>What rg's <c>--color=auto</c> reads from the process: whether standard output is a terminal, the environment and the platform.</summary>
/// <param name="StandardOutputIsTerminal">Whether standard output is a terminal.</param>
/// <param name="ReadVariable">Reads an environment variable, returning <see langword="null"/> when it is unset.</param>
/// <param name="IsWindows">Whether the process runs on Windows, where an unset <c>TERM</c> still allows colour.</param>
public sealed record TerminalEnvironment(bool StandardOutputIsTerminal, Func<string, string?> ReadVariable, bool IsWindows);
