namespace Snip.Fzf.Terminal.Model;

/// <summary>
/// One cell of a <see cref="ScreenFrame"/>: a grapheme, the columns it takes and its style. A wide
/// grapheme (width 2) is followed in its row by <see cref="Continuation"/>, which marks the column its
/// right half covers.
/// </summary>
public readonly record struct ScreenCell
{
    /// <summary>A cell holding one grapheme.</summary>
    /// <param name="grapheme">One grapheme cluster, not empty.</param>
    /// <param name="width">Its display width, 1 or 2.</param>
    /// <param name="style">Its style.</param>
    /// <exception cref="ArgumentException">The grapheme is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The width is not 1 or 2.</exception>
    public ScreenCell(string grapheme, int width, CellStyle style)
    {
        ArgumentException.ThrowIfNullOrEmpty(grapheme);
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, 2);
        Grapheme = grapheme;
        Width = width;
        Style = style;
    }

    private ScreenCell(CellStyle style)
    {
        Grapheme = string.Empty;
        Style = style;
    }

    /// <summary>A space in the default style, what an empty screen is filled with.</summary>
    public static ScreenCell Blank { get; } = new(" ", 1, CellStyle.Default);

    /// <summary>The right half of the wide grapheme to its left: no grapheme, width 0, the default style.</summary>
    public static ScreenCell Continuation { get; } = new(CellStyle.Default);

    /// <summary>The grapheme cluster shown; empty for <see cref="Continuation"/>.</summary>
    public string Grapheme { get; }

    /// <summary>The columns the grapheme takes: 1, 2 for a wide grapheme, 0 for <see cref="Continuation"/>.</summary>
    public int Width { get; }

    /// <summary>The cell's colours and attributes.</summary>
    public CellStyle Style { get; }
}
