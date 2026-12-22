using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>
/// The colour depth fzf 0.76.0 chooses its default theme by (<c>DefaultTheme</c> in <c>src/tui/light_unix.go</c> and
/// <c>light_windows.go</c>, MIT). fzf looks for 256 colours or 16 and never for RGB, which it writes when asked for.
/// </summary>
internal static class TerminalColourSupport
{
    /// <summary>256 colours when <c>TERM</c> holds <c>256</c> or <c>tput colors</c> says more than 16, otherwise 16.</summary>
    public static TerminalColourDepth OnUnix(Func<string, string?> readEnvironmentVariable, Func<int?> tputColours) =>
        readEnvironmentVariable("TERM")?.Contains("256", StringComparison.Ordinal) == true || tputColours() > 16
            ? TerminalColourDepth.Extended256
            : TerminalColourDepth.Basic16;

    /// <summary>16 colours under ConEmu or with <c>TCELL_TRUECOLOR=disable</c>, otherwise 256.</summary>
    public static TerminalColourDepth OnWindows(Func<string, string?> readEnvironmentVariable) =>
        !string.IsNullOrEmpty(readEnvironmentVariable("ConEmuPID")) || readEnvironmentVariable("TCELL_TRUECOLOR") == "disable"
            ? TerminalColourDepth.Basic16
            : TerminalColourDepth.Extended256;
}
