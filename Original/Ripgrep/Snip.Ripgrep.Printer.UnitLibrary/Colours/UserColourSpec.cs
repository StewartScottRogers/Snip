namespace Snip.Ripgrep.Printer.Colours;

/// <summary>One <c>--colors</c> value, <c>type:spec:value</c> or <c>type:none</c>, read as rg 16.0.0 reads it.</summary>
/// <param name="OutputType">The kind of output the spec colours.</param>
/// <param name="Kind">What the spec changes.</param>
/// <param name="Colour">The colour of an <c>fg</c> or <c>bg</c> spec.</param>
/// <param name="Style">The attribute of a <c>style</c> spec.</param>
public sealed record UserColourSpec(ColourOutputType OutputType, ColourSpecKind Kind, TerminalColour? Colour = null, ColourStyle Style = ColourStyle.NoBold)
{
    private const string FormatMessage = "Valid format is '(path|line|column|match|highlight):(fg|bg|style):(value)'.";

    private static readonly string[] OutputTypeNames = ["path", "line", "column", "match", "highlight"];

    private static readonly string[] KindNames = ["none", "fg", "bg", "style"];

    private static readonly string[] StyleNames = ["nobold", "bold", "nointense", "intense", "nounderline", "underline", "noitalic", "italic"];

    /// <summary>Reads one <c>--colors</c> value; names are read in any case and a <c>none</c> spec ignores any value after it.</summary>
    /// <param name="text">The value as given to <c>--colors</c>.</param>
    /// <returns>The spec.</returns>
    /// <exception cref="ColourSpecFormatException">rg refuses the value; the message is rg's.</exception>
    public static UserColourSpec Parse(string text)
    {
        string[] pieces = text.Split(':');
        if (pieces.Length is <= 1 or > 3)
        {
            throw InvalidFormat(text);
        }

        ColourOutputType outputType = (ColourOutputType)IndexOf(OutputTypeNames, pieces[0], $"unrecognized output type '{pieces[0]}'. Choose from: path, line, column, match, highlight.");
        ColourSpecKind kind = (ColourSpecKind)IndexOf(KindNames, pieces[1], $"unrecognized spec type '{pieces[1]}'. Choose from: fg, bg, style, none.");
        return kind == ColourSpecKind.None ? new UserColourSpec(outputType, kind) : ParseValue(outputType, kind, pieces, text);
    }

    private static UserColourSpec ParseValue(ColourOutputType outputType, ColourSpecKind kind, string[] pieces, string text)
    {
        if (pieces.Length < 3)
        {
            throw InvalidFormat(text);
        }

        return kind == ColourSpecKind.Style
            ? new UserColourSpec(outputType, kind, Style: (ColourStyle)IndexOf(StyleNames, pieces[2], $"unrecognized style attribute '{pieces[2]}'. Choose from: {string.Join(", ", StyleNames)}."))
            : new UserColourSpec(outputType, kind, TerminalColour.Parse(pieces[2]));
    }

    /// <summary>The spec <paramref name="current"/> becomes once this value is applied to it.</summary>
    /// <param name="current">The spec before this value.</param>
    /// <returns>The spec after it.</returns>
    public ColourSpec ApplyTo(ColourSpec current) => Kind switch
    {
        ColourSpecKind.None => ColourSpec.None,
        ColourSpecKind.Foreground => current with { Foreground = Colour },
        ColourSpecKind.Background => current with { Background = Colour },
        _ => ApplyStyle(current),
    };

    private ColourSpec ApplyStyle(ColourSpec current)
    {
        bool on = (int)Style % 2 == 1;
        return Style switch
        {
            ColourStyle.NoBold or ColourStyle.Bold => current with { Bold = on },
            ColourStyle.NoIntense or ColourStyle.Intense => current with { Intense = on },
            ColourStyle.NoUnderline or ColourStyle.Underline => current with { Underline = on },
            _ => current with { Italic = on },
        };
    }

    private static int IndexOf(string[] names, string text, string error)
    {
        int index = Array.IndexOf(names, text.ToLowerInvariant());
        return index >= 0 ? index : throw new ColourSpecFormatException(error);
    }

    private static ColourSpecFormatException InvalidFormat(string text) =>
        new($"invalid color spec format: '{text}'. {FormatMessage}");
}
