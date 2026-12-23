using System.Globalization;
using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Grid;

/// <summary>
/// The width eza 0.23.5's grid fits, as measured from the pinned binary: <c>-w</c>/<c>--width</c>
/// wins and <c>COLUMNS</c> is then not read; otherwise <c>COLUMNS</c>, read as Rust reads an
/// unsigned number, and an invalid value ends eza with exit code 3 even under <c>-1</c>; otherwise
/// the terminal's width; and with none of them (output to a pipe) no width, which lists one
/// cell per line.
/// </summary>
public static class GridWidth
{
    /// <summary>The exit code eza ends with when <c>COLUMNS</c> is not a number.</summary>
    public const int InvalidColumnsExitCode = 3;

    /// <summary>Resolves the grid's width.</summary>
    /// <param name="widthOption">The value of <c>-w</c>/<c>--width</c>, or <see langword="null"/> when it is not given.</param>
    /// <param name="columnsVariable">The value of <c>COLUMNS</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="terminalWidth">The terminal's width, or <see langword="null"/> when the output is not a terminal.</param>
    /// <returns>The width, no width, or the error for an invalid <c>COLUMNS</c>, in Snip's own words (ADR-0275) but for Rust's reason.</returns>
    public static GridWidthResolution Resolve(ulong? widthOption, string? columnsVariable, ulong? terminalWidth)
    {
        if (widthOption is not null)
        {
            return new GridWidthResolution(widthOption, null);
        }

        if (columnsVariable is null)
        {
            return new GridWidthResolution(terminalWidth, null);
        }

        string? parseError = ParseUnsigned(columnsVariable, out ulong columns);
        return parseError is null
            ? new GridWidthResolution(columns, null)
            : new GridWidthResolution(null, $"eza: set COLUMNS to the width to list in, a whole number of columns, or unset it; its value {RustDebugText.Quote(columnsVariable)} was refused: {parseError}\n");
    }

    /// <summary>Parses text as Rust parses a <c>usize</c>: an optional <c>+</c>, then decimal digits only.</summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The number, or 0.</param>
    /// <returns>Rust's reason the text is no number, or <see langword="null"/>.</returns>
    internal static string? ParseUnsigned(string text, out ulong value)
    {
        value = 0;
        if (text.Length == 0)
        {
            return "cannot parse integer from empty string";
        }

        string digits = text[0] == '+' ? text[1..] : text;
        if (!IsDecimal(digits))
        {
            return "invalid digit found in string";
        }

        return ulong.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value)
            ? null
            : "number too large to fit in target type";
    }

    private static bool IsDecimal(string digits) => digits.Length > 0 && digits.All(char.IsAsciiDigit);
}
