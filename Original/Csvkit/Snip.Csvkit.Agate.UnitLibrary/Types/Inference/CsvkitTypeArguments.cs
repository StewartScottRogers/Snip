using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Inference;

/// <summary>
/// The parsed csvkit 2.2.0 arguments <c>get_column_types</c> reads from <c>self.args</c>; a tool without an
/// option leaves its default, as <c>getattr(self.args, name, None)</c> reads a missing one.
/// </summary>
/// <param name="Blanks"><c>--blanks</c>: no value is null but those given by <c>--null-value</c>.</param>
/// <param name="NullValues">Each <c>--null-value</c>, in order; <see langword="null"/> for none.</param>
/// <param name="NoInference"><c>-I</c>/<c>--no-inference</c>: every column is <c>Text</c>.</param>
/// <param name="Locale"><c>-L</c>/<c>--locale</c>, the locale of <c>Number</c>'s symbols.</param>
/// <param name="NoLeadingZeroes"><c>--no-leading-zeroes</c>: a number with a leading zero is not a number.</param>
/// <param name="OutQuoting"><c>--out-quoting</c>; 2 (<c>QUOTE_NONNUMERIC</c>) tests only <c>Number</c> then <c>Text</c>.</param>
/// <param name="DateFormat"><c>--date-format</c>, the <c>strptime</c> format of a date.</param>
/// <param name="DatetimeFormat"><c>--datetime-format</c>, the <c>strptime</c> format of a date and time.</param>
public sealed record CsvkitTypeArguments(
    bool Blanks = false,
    IReadOnlyList<string>? NullValues = null,
    bool NoInference = false,
    string Locale = AgateNumberLocale.Default,
    bool NoLeadingZeroes = false,
    int? OutQuoting = null,
    string? DateFormat = null,
    string? DatetimeFormat = null);
