using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Values;

/// <summary>
/// One of <c>format-values</c>' formats, as <c>pkg/mlrval/mlrval_format.go</c> reads it. A format with a number's verb
/// (<c>%08llx</c>, <c>%.3lf</c>, <c>%_d</c>) formats a number as the DSL's <c>fmtnum</c> does and leaves a string alone; any
/// other formats the value's text.
/// </summary>
internal sealed class ValueFormat
{
    private static readonly Regex NumberDirective = new("%[-+# 0-9.]*(?:_l*[diuUDf]|l*[diuUDxXoObfFeEgG])", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private readonly Func<MillerValue, MillerValue> format;

    private ValueFormat(Func<MillerValue, MillerValue> format)
    {
        this.format = format;
    }

    /// <summary>Reads a format.</summary>
    /// <param name="format">The format as given.</param>
    /// <param name="formatNumber">The DSL's <c>fmtnum</c>.</param>
    /// <returns>The format.</returns>
    /// <exception cref="VerbStoppedException">The format has no <c>%</c> or more than one; mlr says so on standard output and on standard error.</exception>
    public static ValueFormat Create(string format, VerbBuiltInFunction formatNumber)
    {
        int percentAt = format.IndexOf('%', StringComparison.Ordinal);
        if (percentAt < 0 || format.IndexOf('%', percentAt + 1) >= 0)
        {
            string reason = percentAt < 0 ? "no leading \"%\"" : "needs no \"%\" after the first";
            string message = $"mlr: unhandled format string \"{format}\": {reason}\n";
            throw new VerbStoppedException(message) { StandardOutputText = message };
        }

        if (NumberDirective.IsMatch(format))
        {
            MillerValue formatValue = MillerValue.FromString(format);
            return new ValueFormat(value => value.IsNumeric ? formatNumber(value, formatValue) : value);
        }

        GoTextFormat textFormat = GoTextFormat.Parse(format);
        return new ValueFormat(value => MillerValue.FromString(textFormat.Format(value.OutputText)));
    }

    /// <summary>Formats a value.</summary>
    /// <param name="value">A number, a string or the empty value.</param>
    /// <returns>The formatted value.</returns>
    public MillerValue Format(MillerValue value) => this.format(value);
}
