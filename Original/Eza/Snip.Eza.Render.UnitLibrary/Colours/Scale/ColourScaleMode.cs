namespace Snip.Eza.Render.Colours.Scale;

/// <summary>How eza's <c>--color-scale</c> colours a cell (<c>--color-scale-mode</c>).</summary>
public enum ColourScaleMode
{
    /// <summary>A 24-bit colour shaded by the value's place in the listing's range, eza's default.</summary>
    Gradient,

    /// <summary>The size keys' own styles, with no shading.</summary>
    Fixed,
}
