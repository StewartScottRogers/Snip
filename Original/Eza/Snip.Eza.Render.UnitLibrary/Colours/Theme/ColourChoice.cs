namespace Snip.Eza.Render.Colours.Theme;

/// <summary>Decides whether eza colours its output, from <c>--color</c>, <c>NO_COLOR</c> and whether the output is a terminal.</summary>
/// <remarks>
/// Measured on eza 0.23.5: <c>always</c> colours even with <c>NO_COLOR=1</c> and a pipe; <c>never</c> colours nothing,
/// even on a terminal; <c>auto</c> colours a terminal only while <c>NO_COLOR</c> is unset - set to anything,
/// the empty string and <c>0</c> included, it turns colours off.
/// </remarks>
public static class ColourChoice
{
    /// <summary>Returns whether eza colours its output.</summary>
    /// <param name="when">The <c>--color</c> value; <see cref="ColourWhen.Auto"/> when the option is absent.</param>
    /// <param name="noColour">The value of the <c>NO_COLOR</c> environment variable, or <see langword="null"/> when it is unset.</param>
    /// <param name="outputIsTerminal">Whether standard output is a terminal.</param>
    /// <returns><see langword="true"/> when the output is coloured.</returns>
    public static bool ShouldColour(ColourWhen when, string? noColour, bool outputIsTerminal) => when switch
    {
        ColourWhen.Always => true,
        ColourWhen.Never => false,
        _ => outputIsTerminal && noColour is null,
    };
}
