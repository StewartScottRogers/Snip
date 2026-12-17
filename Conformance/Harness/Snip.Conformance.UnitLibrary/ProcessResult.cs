namespace Snip.Conformance;

/// <summary>What one program run produced.</summary>
/// <param name="ExitCode">The exit code.</param>
/// <param name="StandardOutput">The exact bytes written to standard output.</param>
/// <param name="StandardError">The exact bytes written to standard error.</param>
public sealed record ProcessResult(int ExitCode, ReadOnlyMemory<byte> StandardOutput, ReadOnlyMemory<byte> StandardError);
