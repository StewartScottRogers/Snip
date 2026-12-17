namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// What parsing came to: the values, or an exit with argparse's exit code and the text it
/// wrote (help or version on standard output and 0; usage and an error on standard error and 2).
/// </summary>
/// <param name="Values">The parsed values, or <see langword="null"/> when argparse exited.</param>
/// <param name="ExitCode">0 when parsed or after help or version; 2 after an error.</param>
/// <param name="StandardOutput">What argparse wrote to standard output.</param>
/// <param name="StandardError">What argparse wrote to standard error.</param>
public sealed record ArgumentParseOutcome(ArgumentValues? Values, int ExitCode, string StandardOutput, string StandardError);
