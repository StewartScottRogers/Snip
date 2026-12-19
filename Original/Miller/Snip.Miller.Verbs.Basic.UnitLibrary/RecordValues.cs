using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// The text forms of records and values Miller's verbs group and compare by: a value's
/// <c>String()</c>, the comma-joined values of selected fields (<c>GetSelectedValuesJoined</c>) and
/// a whole record as JSON, which is what <c>uniq -a</c> tells records apart by.
/// </summary>
internal static class RecordValues
{
    private static readonly Regex JsonNumberSyntax = new(@"^-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?$", RegexOptions.CultureInvariant);

    /// <summary>Gets a value's text as Go's <c>Mlrval.String()</c>: its output text, or JSON for a map or an array.</summary>
    public static string Text(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array ? Json(value) : value.OutputText;

    /// <summary>Joins the selected fields' texts with commas; <see langword="false"/> when the record lacks one.</summary>
    public static bool TryJoinSelected(MillerMap record, IReadOnlyList<string> names, out string key) =>
        TrySelect(record, names, out key, out _);

    /// <summary>Joins the selected fields' texts with commas and copies their values; <see langword="false"/> when the record lacks one.</summary>
    public static bool TrySelect(MillerMap record, IReadOnlyList<string> names, out string key, out List<MillerValue> values)
    {
        values = new List<MillerValue>(names.Count);
        key = string.Empty;
        foreach (string name in names)
        {
            if (!record.Contains(name))
            {
                return false;
            }

            values.Add(record.Get(name).DeepCopy());
        }

        key = string.Join(',', values.Select(Text));
        return true;
    }

    /// <summary>Gets a record's JSON form: two records with the same form are the same record to <c>uniq -a</c>.</summary>
    public static string Json(MillerMap record) =>
        "{" + string.Join(",", record.Select(field => QuoteJson(field.Key) + ":" + Json(field.Value))) + "}";

    /// <summary>Formats a float as Go's <c>strconv.FormatFloat(value, 'f', -1, 64)</c>: the shortest digits that read back, never in exponent form.</summary>
    public static string FormatFloatPlain(double value)
    {
        if (!double.IsFinite(value))
        {
            return double.IsNaN(value) ? "NaN" : (value > 0 ? "+Inf" : "-Inf");
        }

        string shortest = value.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = shortest.IndexOf('E', StringComparison.Ordinal);
        return exponentAt < 0 ? shortest : ExpandExponent(shortest[..exponentAt], int.Parse(shortest[(exponentAt + 1)..], CultureInfo.InvariantCulture));
    }

    private static string Json(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Int or MillerValueKind.Float => JsonNumber(value),
        MillerValueKind.String or MillerValueKind.Empty => QuoteJson(value.OutputText),
        MillerValueKind.Map or MillerValueKind.Array => JsonCollection(value),
        _ => value.OutputText,
    };

    private static string JsonNumber(MillerValue value)
    {
        if (value.Kind == MillerValueKind.Int)
        {
            return value.IntValue.ToString(CultureInfo.InvariantCulture);
        }

        return JsonNumberSyntax.IsMatch(value.OutputText) ? value.OutputText : FormatFloatPlain(value.FloatValue);
    }

    private static string JsonCollection(MillerValue value) =>
        value.Kind == MillerValueKind.Map ? Json(value.MapValue) : "[" + string.Join(",", value.ArrayValue.Select(Json)) + "]";

    private static string QuoteJson(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (char character in text)
        {
            quoted.Append(character switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                < ' ' => "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture),
                _ => character.ToString(),
            });
        }

        return quoted.Append('"').ToString();
    }

    private static string ExpandExponent(string mantissa, int exponent)
    {
        bool negative = mantissa.StartsWith('-');
        string unsigned = negative ? mantissa[1..] : mantissa;
        int point = unsigned.IndexOf('.', StringComparison.Ordinal);
        string digits = unsigned.Replace(".", string.Empty, StringComparison.Ordinal);
        int pointAt = (point < 0 ? unsigned.Length : point) + exponent;
        string plain = exponent > 0 ? digits + new string('0', pointAt - digits.Length) : "0." + new string('0', -pointAt) + digits;
        return (negative ? "-" : string.Empty) + plain;
    }
}
