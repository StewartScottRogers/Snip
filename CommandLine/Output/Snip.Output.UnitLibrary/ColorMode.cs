namespace Snip.Output;

/// <summary>When a command colours its output, as chosen by an option such as fd's <c>--color</c>.</summary>
public enum ColorMode
{
    /// <summary>Colour only when the output is a terminal and the environment does not forbid it.</summary>
    Auto,

    /// <summary>Always colour, whatever the environment says.</summary>
    Always,

    /// <summary>Never colour.</summary>
    Never,
}
