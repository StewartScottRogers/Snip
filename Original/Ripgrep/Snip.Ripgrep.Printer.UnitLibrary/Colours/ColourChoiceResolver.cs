namespace Snip.Ripgrep.Printer.Colours;

/// <summary>Decides whether rg colours its output, as rg 16.0.0 does for each <see cref="ColourChoice"/>.</summary>
public static class ColourChoiceResolver
{
    /// <summary>Whether output is coloured: <c>always</c> and <c>ansi</c> always colour (even under <c>NO_COLOR</c>), <c>never</c> never does, and <c>auto</c> colours only on a terminal whose environment allows it.</summary>
    /// <param name="choice">The <c>--color</c> value.</param>
    /// <param name="environment">The terminal and environment <c>auto</c> reads.</param>
    /// <returns><see langword="true"/> when output is coloured.</returns>
    public static bool UsesColour(ColourChoice choice, TerminalEnvironment environment) => choice switch
    {
        ColourChoice.Never => false,
        ColourChoice.Auto => environment.StandardOutputIsTerminal && EnvironmentAllowsColour(environment),
        _ => true,
    };

    /// <summary>
    /// Whether the environment allows colour under <c>auto</c>: <c>TERM=dumb</c> and any <c>NO_COLOR</c> turn it off,
    /// and an unset <c>TERM</c> turns it off everywhere but Windows.
    /// </summary>
    /// <param name="environment">The environment to read.</param>
    /// <returns><see langword="true"/> when the environment allows colour.</returns>
    public static bool EnvironmentAllowsColour(TerminalEnvironment environment)
    {
        string? term = environment.ReadVariable("TERM");
        bool termAllows = term is null ? environment.IsWindows : term != "dumb";
        return termAllows && environment.ReadVariable("NO_COLOR") is null;
    }
}
