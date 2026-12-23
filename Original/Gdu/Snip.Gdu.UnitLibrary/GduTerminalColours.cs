using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.Gdu.Report.Text.Colour;

namespace Snip.Gdu;

/// <summary>Chooses whether a run prints gdu's terminal form of a listing or of the mounted disks, and in which colours (ADR-0294).</summary>
internal static class GduTerminalColours
{
    /// <summary>
    /// Gives the colours when standard output is a terminal and neither <c>-c</c> nor the config file's <c>no-color</c> is set,
    /// and then makes a Windows console act on the escapes about to be written.
    /// </summary>
    /// <param name="options">The run's options.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="invocation">The run's streams.</param>
    /// <returns>The colours, or <see langword="null"/> when gdu prints the plain form it prints to a pipe.</returns>
    public static BoldColourText? Choose(GduOptions options, GduEnvironment environment, SnipInvocation invocation)
    {
        if (options.NoColor || !environment.OutputIsTerminal(invocation))
        {
            return null;
        }

        BoldColourText colours = BoldColourText.FromEnvironment(environment.ReadVariable);
        if (colours.WritesEscapes)
        {
            environment.EnableConsoleEscapes();
        }

        return colours;
    }
}
