using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>What one program run under <see cref="PtyDriver"/> produced.</summary>
/// <param name="ExitCode">The exit code; 128 plus the signal number when a signal ended the program, so 137 when the driver killed it.</param>
/// <param name="TerminalOutput">Every byte written to the terminal, the echo of typed keys included.</param>
/// <param name="FinalFrame">
/// The last full screen: the alternate screen as the program left it when it used one (fzf without
/// <c>--height</c>), otherwise the primary screen.
/// </param>
/// <param name="PrimaryFrame">The primary screen at the end: what the user still sees once the program is gone.</param>
/// <param name="StandardOutput">The bytes written to standard output, which is a file and not the terminal.</param>
/// <param name="WasKilled">Whether the program was still running at the script's exit timeout and was killed.</param>
internal sealed record PtyResult(
    int ExitCode,
    ReadOnlyMemory<byte> TerminalOutput,
    ScreenFrame FinalFrame,
    ScreenFrame PrimaryFrame,
    ReadOnlyMemory<byte> StandardOutput,
    bool WasKilled);
