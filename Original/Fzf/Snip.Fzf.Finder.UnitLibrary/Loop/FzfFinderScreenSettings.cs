using Snip.Fzf.Options;

namespace Snip.Fzf.Finder.Loop;

/// <summary>What the options ask of the terminal.</summary>
/// <param name="IsFullscreen">Whether the finder takes the alternate screen, or lines of the main one (<c>--height</c>).</param>
/// <param name="ClearsOnExit">Whether it clears what it drew when it ends (<c>--no-clear</c> keeps it).</param>
/// <param name="HasMouse">Whether the terminal reports the mouse (<c>--no-mouse</c> turns it off).</param>
/// <param name="TerminalProgram">The <c>TERM_PROGRAM</c> variable, which decides what the terminal is asked at startup.</param>
internal sealed record FzfFinderScreenSettings(bool IsFullscreen, bool ClearsOnExit, bool HasMouse, string? TerminalProgram)
{
    /// <summary>The settings the options and the terminal's program give.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="isFullscreen">Whether <c>--height</c> leaves the finder the whole screen.</param>
    /// <param name="terminalProgram">The <c>TERM_PROGRAM</c> variable, null when it is not set.</param>
    /// <returns>The settings.</returns>
    public static FzfFinderScreenSettings From(FzfOptions options, bool isFullscreen, string? terminalProgram) => new(
        isFullscreen,
        FzfInteractiveOptions.IsOn(options, "clear", "no-clear", defaultValue: true),
        !options.InteractiveSettings.ContainsKey("no-mouse"),
        terminalProgram);
}
