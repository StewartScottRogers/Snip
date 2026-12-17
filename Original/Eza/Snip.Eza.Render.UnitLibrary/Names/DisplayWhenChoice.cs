namespace Snip.Eza.Render.Names;

/// <summary>Decides whether a <see cref="DisplayWhen"/> value shows its decoration.</summary>
/// <remarks>
/// Measured on eza 0.23.5 with output to a pipe: <c>--icons=always</c>, <c>-F=always</c> and <c>--hyperlink=always</c> decorate
/// every name; <c>auto</c> and <c>never</c> decorate none.
/// </remarks>
public static class DisplayWhenChoice
{
    /// <summary>Returns whether the decoration is shown.</summary>
    /// <param name="when">The option's value.</param>
    /// <param name="outputIsTerminal">Whether standard output is a terminal.</param>
    /// <returns><see langword="true"/> when the decoration is shown.</returns>
    public static bool IsShown(DisplayWhen when, bool outputIsTerminal) => when switch
    {
        DisplayWhen.Always => true,
        DisplayWhen.Never => false,
        _ => outputIsTerminal,
    };
}
