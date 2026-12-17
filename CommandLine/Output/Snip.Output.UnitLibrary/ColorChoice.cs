namespace Snip.Output;

/// <summary>The value of an upstream's <c>--color</c> option.</summary>
public enum ColorChoice
{
    /// <summary>Colour when standard output is a terminal and <c>NO_COLOR</c> is not set.</summary>
    Auto,

    /// <summary>Always colour, whatever the terminal and <c>NO_COLOR</c>.</summary>
    Always,

    /// <summary>Never colour.</summary>
    Never,
}
