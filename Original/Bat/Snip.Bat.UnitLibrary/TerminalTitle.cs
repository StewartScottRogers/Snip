using Snip.Bat.Themes.Selection;

namespace Snip.Bat;

/// <summary>The terminal title <c>--set-terminal-title</c> sets, translated from <c>get_new_terminal_title</c> and
/// <c>set_terminal_title_to</c> in src/bin/bat/main.rs.</summary>
internal static class TerminalTitle
{
    private const string SetTitleStart = "\u001b]0;";

    private const string SetTitleEnd = "\u0007";

    /// <summary>The escape sequence (OSC 0) that sets the title to <c>bat: </c> and the inputs' titles, their control
    /// characters made visible so that a file's name cannot end the sequence early.</summary>
    /// <param name="inputs">The inputs, in order.</param>
    /// <returns>The escape sequence.</returns>
    public static string EscapeSequence(IReadOnlyList<BatInput> inputs) =>
        SetTitleStart + TerminalTextSanitizer.Sanitize("bat: " + string.Join(", ", inputs.Select(input => input.Title))) + SetTitleEnd;
}
