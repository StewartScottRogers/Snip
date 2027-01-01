namespace Snip.TerminalDevices;

/// <summary>The size a terminal device reports, in character cells, and its height in pixels where it says.</summary>
/// <param name="Columns">The number of columns, the width.</param>
/// <param name="Rows">The number of rows, the height.</param>
public readonly record struct TerminalDeviceSize(int Columns, int Rows)
{
    /// <summary>The height of all the rows in pixels, or 0 when the terminal does not say, as on Windows.</summary>
    public int PixelHeight { get; init; }
}
