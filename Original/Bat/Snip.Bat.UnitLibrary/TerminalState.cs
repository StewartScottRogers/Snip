using Snip.Bat.Decorations.Style;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>What bat's automatic choices of colour, decorations, wrapping and paging depend on besides the options
/// (<c>is_interactive_output</c> and its callers in src/bin/bat/app.rs).</summary>
/// <param name="IsOutput">Whether the command writes to the process's own standard output and that is a terminal.</param>
/// <param name="IsInput">Whether the command reads the process's own standard input and that is a terminal.</param>
/// <param name="Width">The terminal's width, or the one bat's console library reports when output is no terminal or it does not tell.</param>
/// <param name="RefusesColour">Whether <c>NO_COLOR</c> is set to anything but nothing.</param>
internal sealed record TerminalState(bool IsOutput, bool IsInput, int Width, bool RefusesColour)
{
    /// <summary>Asks the system about the streams of one run.</summary>
    /// <param name="system">The environment and the terminal.</param>
    /// <param name="invocation">The standard streams.</param>
    /// <returns>The state.</returns>
    public static TerminalState Of(BatSystem system, SnipInvocation invocation)
    {
        bool isOutput = system.Pagers.IsTerminal(invocation.Output);
        int? width = isOutput ? system.Terminal.OutputWidth : null;
        return new TerminalState(
            isOutput,
            system.Terminal.IsInput(invocation.Input),
            width is > 0 ? width.Value : TerminalWidth.WithoutConsole(system.Windows),
            !string.IsNullOrEmpty(system.ReadVariable("NO_COLOR")));
    }
}
