namespace Snip.Eza.Options;

/// <summary>The outcome of reading eza's command line: the options, or the error eza writes and its exit code.</summary>
/// <param name="Options">The options, or <see langword="null"/> when eza refuses the command line.</param>
/// <param name="ErrorText">The standard error text eza writes, byte for byte, or <see langword="null"/>.</param>
/// <param name="ExitCode">0 for options; 2 for an argument parser error; 3 for a strict-mode refusal.</param>
public sealed record EzaOptionsParseResult(EzaOptions? Options, string? ErrorText, int ExitCode);
