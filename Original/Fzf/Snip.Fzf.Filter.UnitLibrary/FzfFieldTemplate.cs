using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>
/// A <c>--with-nth</c> or <c>--accept-nth</c> template, translated from fzf 0.76.0's <c>nthTransformer</c>
/// (<c>src/options.go</c>): text holding field placeholders (<c>{1}</c>, <c>{2..}</c>, <c>{1,3}</c>) and <c>{n}</c>, the
/// record's position. Any other text, braces and backslashes included, stands for itself.
/// </summary>
public sealed class FzfFieldTemplate
{
    // fzf's own placeholder expression; its ",-." is the range of the three characters ',', '-' and '.'.
    private static readonly Regex Placeholder = new(@"\{[0-9,-.]+\}|\{n\}", RegexOptions.CultureInvariant);

    private readonly IReadOnlyList<PartText> parts;

    private FzfFieldTemplate(IReadOnlyList<PartText> parts) => this.parts = parts;

    // The text one part of the template stands for in a record.
    private delegate string PartText(IReadOnlyList<FzfFieldToken> fields, int recordIndex, FzfFieldDelimiter delimiter);

    /// <summary>Returns the template an option's value holds.</summary>
    /// <param name="selection">The parsed <c>--with-nth</c> or <c>--accept-nth</c> value, or <see langword="null"/> when the option is not given.</param>
    /// <returns>The template, or <see langword="null"/> when the option is not given or holds field ranges.</returns>
    public static FzfFieldTemplate? FromSelection(FzfFieldSelection? selection) =>
        selection is { Ranges: null } ? Parse(selection.Expression) : null;

    /// <summary>
    /// Reads a template. A placeholder of field index characters that is no valid field expression, such as
    /// <c>{0}</c> or <c>{,}</c>, stands for nothing, as in fzf.
    /// </summary>
    /// <param name="expression">The template as given on the command line.</param>
    /// <returns>The template.</returns>
    public static FzfFieldTemplate Parse(string expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        List<PartText> parts = [];
        int literalStart = 0;
        foreach (Match placeholder in Placeholder.Matches(expression))
        {
            parts.Add(Literal(expression[literalStart..placeholder.Index]));
            parts.Add(ParsePlaceholder(placeholder.Value[1..^1]));
            literalStart = placeholder.Index + placeholder.Length;
        }

        parts.Add(Literal(expression[literalStart..]));
        return new FzfFieldTemplate(parts);
    }

    /// <summary>Fills the template for one record. Each field placeholder loses the delimiter (or blanks) it ends with.</summary>
    /// <param name="fields">The record's fields.</param>
    /// <param name="recordIndex">The record's position among every record read, from 0, which <c>{n}</c> stands for.</param>
    /// <param name="delimiter">How the fields were split.</param>
    /// <returns>The filled template.</returns>
    internal string Fill(IReadOnlyList<FzfFieldToken> fields, int recordIndex, FzfFieldDelimiter delimiter) =>
        string.Concat(parts.Select(part => part(fields, recordIndex, delimiter)));

    private static PartText Literal(string text) => (_, _, _) => text;

    private static PartText ParsePlaceholder(string content)
    {
        if (content == "n")
        {
            return (_, recordIndex, _) => recordIndex.ToString(CultureInfo.InvariantCulture);
        }

        List<FzfFieldRange> ranges = [];
        foreach (string expression in content.Split(','))
        {
            if (ParseRange(expression) is not { } range)
            {
                return Literal(string.Empty);
            }

            ranges.Add(range);
        }

        return (fields, _, delimiter) => FzfFieldTokenizer.StripLastDelimiter(FzfFilterItem.JoinFields(fields, ranges), delimiter);
    }

    // fzf's ParseRange: "N", "N..", "..N", "N..M" or "..".
    private static FzfFieldRange? ParseRange(string expression)
    {
        string[] bounds = expression.Split("..", 2);
        int? begin = ParseIndex(bounds[0]);
        if (bounds.Length == 1)
        {
            return begin is null ? null : new FzfFieldRange(begin, begin);
        }

        int? end = ParseIndex(bounds[1]);
        bool valid = IsOpenOrIndex(bounds[0], begin) && IsOpenOrIndex(bounds[1], end) && !RunsFromEndToStart(begin, end);
        return valid ? new FzfFieldRange(begin, end) : null;
    }

    // A range from a field counted from the end to one counted from the start, such as "-2..1", is invalid.
    private static bool RunsFromEndToStart(int? begin, int? end) => begin is < 0 && end is > 0;

    private static bool IsOpenOrIndex(string bound, int? index) => bound.Length == 0 || index is not null;

    // A field index; 0 is none. fzf reads 64-bit indexes: one past int's range names a field no record has, as int's limit does.
    private static int? ParseIndex(string text) =>
        long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long index) && index != 0
            ? (int)Math.Clamp(index, -int.MaxValue, int.MaxValue)
            : null;
}
