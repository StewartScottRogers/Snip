namespace Snip.Bat.Themes.Selection;

/// <summary>Finds the terminal's colour scheme, bat's <c>ColorSchemeDetector</c> trait.</summary>
public interface IColourSchemeDetector
{
    /// <summary>Gets a value indicating whether <c>--theme=auto</c> should ask: whether standard output is a terminal, since a
    /// program that reads the output, such as a pager, may be using the terminal itself.</summary>
    bool ShouldDetect { get; }

    /// <summary>Asks the terminal.</summary>
    /// <returns>The colour scheme, or <see langword="null"/> when the terminal does not say.</returns>
    ColourScheme? Detect();
}
