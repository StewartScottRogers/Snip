using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Grid;

/// <summary>Reads <c>EZA_GRID_ROWS</c>, the fewest lines the grid-details view (<c>-l -G</c>) must fill to be used instead of the long table.</summary>
/// <remarks>
/// Measured on eza 0.23.5: the value is read as Rust reads an unsigned number, and anything else ends eza with exit code 3 and
/// <c>eza: Value "x" not valid for environment variable EZA_GRID_ROWS: invalid digit found in string</c>. eza reads it whenever
/// <c>-l</c> and <c>-G</c> are given, even with <c>-T</c> or without a known width, but not under <c>--code</c>.
/// </remarks>
public static class GridRows
{
    /// <summary>Reads the variable.</summary>
    /// <param name="variable">The variable's name, for the error: <c>EZA_GRID_ROWS</c> or <c>EXA_GRID_ROWS</c>.</param>
    /// <param name="value">Its value, or <see langword="null"/> when it is unset.</param>
    /// <returns>The fewest lines, or the error.</returns>
    public static GridRowsResolution Resolve(string variable, string? value)
    {
        if (value is null)
        {
            return new GridRowsResolution(0, null);
        }

        string? parseError = GridWidth.ParseUnsigned(value, out ulong rows);
        return parseError is null
            ? new GridRowsResolution(rows, null)
            : new GridRowsResolution(0, $"eza: Value {RustDebugText.Quote(value)} not valid for environment variable {variable}: {parseError}\n");
    }
}
