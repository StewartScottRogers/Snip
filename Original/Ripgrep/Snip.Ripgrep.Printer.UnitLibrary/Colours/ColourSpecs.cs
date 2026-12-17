namespace Snip.Ripgrep.Printer.Colours;

/// <summary>The colour and style of every kind of output: rg 16.0.0's defaults with each <c>--colors</c> value applied in order.</summary>
/// <param name="Path">The spec for file paths.</param>
/// <param name="Line">The spec for line numbers.</param>
/// <param name="Column">The spec for column numbers.</param>
/// <param name="Match">The spec for matched text.</param>
/// <param name="Highlight">The spec for the rest of a matching line.</param>
public sealed record ColourSpecs(ColourSpec Path, ColourSpec Line, ColourSpec Column, ColourSpec Match, ColourSpec Highlight)
{
    /// <summary>
    /// rg's defaults: paths cyan on Windows and magenta elsewhere, line numbers green, matches bold red,
    /// and no colour for columns and highlight.
    /// </summary>
    /// <param name="isWindows">Whether the process runs on Windows.</param>
    /// <returns>The default specs.</returns>
    public static ColourSpecs Default(bool isWindows) => new(
        Coloured(isWindows ? 6 : 5),
        Coloured(2),
        ColourSpec.None,
        Coloured(1) with { Bold = true },
        ColourSpec.None);

    /// <summary>These specs with each value applied in the order given, so a later value wins.</summary>
    /// <param name="values">The <c>--colors</c> values in command-line order.</param>
    /// <returns>The specs after every value.</returns>
    public ColourSpecs Apply(IEnumerable<UserColourSpec> values) => values.Aggregate(this, (specs, value) => specs.Apply(value));

    /// <summary>These specs with one value applied to the spec of its output type.</summary>
    /// <param name="value">The <c>--colors</c> value.</param>
    /// <returns>The specs after the value.</returns>
    public ColourSpecs Apply(UserColourSpec value) => value.OutputType switch
    {
        ColourOutputType.Path => this with { Path = value.ApplyTo(Path) },
        ColourOutputType.Line => this with { Line = value.ApplyTo(Line) },
        ColourOutputType.Column => this with { Column = value.ApplyTo(Column) },
        ColourOutputType.Match => this with { Match = value.ApplyTo(Match) },
        _ => this with { Highlight = value.ApplyTo(Highlight) },
    };

    private static ColourSpec Coloured(int ansiIndex) =>
        ColourSpec.None with { Foreground = new TerminalColour(TerminalColourKind.Named, (byte)ansiIndex) };
}
