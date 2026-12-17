namespace Snip.Eza.Render.Colours.Scale;

/// <summary>The cells eza's <c>--color-scale</c> colours by where their value falls in the listing's range.</summary>
[Flags]
public enum ColourScaleFields
{
    /// <summary>No cell: <c>--color-scale</c> was not given.</summary>
    None = 0,

    /// <summary>The date cells (<c>--color-scale=age</c>).</summary>
    Age = 1,

    /// <summary>The size cells (<c>--color-scale=size</c>).</summary>
    Size = 2,

    /// <summary>Both (<c>--color-scale=all</c>).</summary>
    All = Age | Size,
}
