using System.Net;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep;

/// <summary>
/// The colour and hyperlink options of <c>snip search</c>'s printer, resolved from rg's <c>--color</c>, <c>--colors</c>,
/// <c>--hyperlink-format</c> and <c>--hostname-bin</c> as rg 16.0.0 resolves them.
/// </summary>
/// <param name="Colours">The colours, or <see langword="null"/> when colour is off.</param>
/// <param name="Hyperlinks">How paths are hyperlinked (written only while colour is on).</param>
public sealed record RipgrepPrinterColours(ColourSpecs? Colours, PrinterHyperlinks Hyperlinks)
{
    /// <summary>
    /// Resolves the options. Colour is on for <c>always</c> and <c>ansi</c>, and for <c>auto</c> only on a terminal the environment
    /// allows; <c>--colors</c> apply over rg's defaults in order. As rg does, the hostname is found (running any
    /// <c>--hostname-bin</c> program) whatever the format.
    /// </summary>
    /// <param name="settings">The parsed settings; their <c>--colors</c> and <c>--hyperlink-format</c> values were checked while parsing.</param>
    /// <param name="terminal">Standard output's terminal state, the environment and the platform.</param>
    /// <param name="hostname">Finds the hostname.</param>
    /// <param name="absolutePath">Turns a printed path into the absolute path its hyperlink points at.</param>
    /// <returns>The options.</returns>
    public static RipgrepPrinterColours Resolve(RipgrepSettings settings, TerminalEnvironment terminal, RipgrepHostname hostname, Func<string, string?> absolutePath)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(terminal);
        ArgumentNullException.ThrowIfNull(hostname);
        bool colour = ColourChoiceResolver.UsesColour(Choice(settings.Color), terminal);
        ColourSpecs? colours = colour ? ColourSpecs.Default(terminal.IsWindows).Apply(settings.Colors.Select(UserColourSpec.Parse)) : null;
        PrinterHyperlinks hyperlinks = new(
            HyperlinkFormat.Parse(settings.HyperlinkFormat ?? "none", terminal.IsWindows),
            hostname.Find(settings.HostnameBin),
            HyperlinkEnvironment.WslPrefix(terminal.ReadVariable, terminal.IsWindows),
            absolutePath,
            terminal.IsWindows);
        return new RipgrepPrinterColours(colours, hyperlinks);
    }

    /// <summary>Resolves the options for one run on a machine.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="toTerminal">Whether standard output is a terminal.</param>
    /// <returns>The options.</returns>
    internal static RipgrepPrinterColours Resolve(RipgrepSettings settings, RipgrepEnvironment environment, bool toTerminal) => Resolve(
        settings,
        new TerminalEnvironment(toTerminal, environment.ReadVariable, environment.IsWindows),
        new RipgrepHostname(environment.ProgramStarter, environment.Programs, Dns.GetHostName),
        path => HyperlinkTarget.Resolve(Path.GetFullPath(RipgrepPathFiles.ReachedOrSame(Path.Combine(environment.WorkingDirectory, path))), environment.IsWindows));

    // The two enums name the same four values: never, auto, always and ansi.
    private static ColourChoice Choice(RipgrepColorChoice choice) => Enum.Parse<ColourChoice>(choice.ToString());
}
