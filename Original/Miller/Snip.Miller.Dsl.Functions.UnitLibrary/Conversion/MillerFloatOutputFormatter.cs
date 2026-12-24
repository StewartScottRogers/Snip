namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Makes what <c>--ofmt</c> and <c>MLR_OFMT</c> format floats with, as the <c>FormatFloat</c> methods of
/// <c>pkg/mlrval/mlrval_format.go</c> do: <c>fmtnum</c>'s formats, but a format without a number's verb, such as
/// <c>%s</c>, gives the float's shortest digits and nothing else of the format.
/// </summary>
public static class MillerFloatOutputFormatter
{
    /// <summary>
    /// The longest format, width and precision. A double needs at most 1,074 digits after the point to be written exactly; mlr takes a
    /// width of ten million, with which a small input asks for more text than memory holds (ADR-0341).
    /// </summary>
    public const int LongestFormat = 1100;

    /// <summary>Chooses the format.</summary>
    /// <param name="userFormat">The format as given, not empty.</param>
    /// <param name="error">Why there is none, as one line without its line feed; otherwise <see langword="null"/>.</param>
    /// <returns>What gives a float its text, or <see langword="null"/> when the format cannot be used.</returns>
    public static Func<double, string>? TryCreate(string userFormat, out string? error)
    {
        ArgumentNullException.ThrowIfNull(userFormat);
        MillerNumberFormat? format = MillerNumberFormat.TryCreate(userFormat);
        error = format is null ? MillerNumberFormat.DescribeUnhandled(userFormat) : DescribeTooLong(format);
        return error is null ? format!.FormatFloat : null;
    }

    private static string? DescribeTooLong(MillerNumberFormat format) =>
        format.LongestPart > LongestFormat
            ? $"mlr: snip formats no float with a format, width or precision of more than {LongestFormat} characters."
            : null;
}
