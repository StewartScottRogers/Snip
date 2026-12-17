namespace Snip.Bat.Themes.Engine;

/// <summary>Decides between 24-bit and 8-bit colour as bat 0.27.0 does, from <c>COLORTERM</c>.</summary>
public static class TrueColourDetection
{
    /// <summary>Tells whether bat writes 24-bit colour: <c>COLORTERM</c> is <c>truecolor</c> or <c>24bit</c>.</summary>
    /// <param name="colorTerm">The value of <c>COLORTERM</c>, or <see langword="null"/> when it is unset.</param>
    /// <returns>Whether colours are written as 24-bit.</returns>
    public static bool IsTrueColour(string? colorTerm) => colorTerm is "truecolor" or "24bit";
}
