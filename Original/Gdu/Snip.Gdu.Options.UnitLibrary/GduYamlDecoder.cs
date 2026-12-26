using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Gdu.Options;

/// <summary>
/// yaml.v3's decoding of one node into a Go bool, int, string or []string, with its error text
/// (<c>line 1: cannot unmarshal !!str `x` into int</c>).
/// </summary>
internal static partial class GduYamlDecoder
{
    private static readonly string[] Bools = ["true", "True", "TRUE", "false", "False", "FALSE"];

    // yaml.v3 still decodes YAML 1.1's bools into a Go bool.
    private static readonly string[] TrueTexts = ["true", "True", "TRUE", "y", "Y", "yes", "Yes", "YES", "on", "On", "ON"];
    private static readonly string[] FalseTexts = ["false", "False", "FALSE", "n", "N", "no", "No", "NO", "off", "Off", "OFF"];

    /// <summary>
    /// Decodes <paramref name="node"/> into a value of <paramref name="kind"/>; returns yaml.v3's
    /// error line on failure, else null.
    /// </summary>
    public static string? Decode(GduYamlNode node, GduSettingKind kind, string goType, out GduSettingValue value)
    {
        value = new GduSettingValue(false, 0, "", []);
        return node switch
        {
            GduYamlScalar { IsNull: true } => null,
            GduYamlScalar scalar => DecodeScalar(scalar, kind, goType, out value),
            GduYamlSequence sequence when kind == GduSettingKind.StringList => DecodeList(sequence, out value),
            _ => Mismatch(node, goType),
        };
    }

    /// <summary>yaml.v3's error for a node that cannot go into <paramref name="goType"/>.</summary>
    public static string Mismatch(GduYamlNode node, string goType)
    {
        string described = node switch
        {
            GduYamlScalar scalar => $"{Tag(scalar)} `{Shorten(scalar.Text)}`",
            GduYamlSequence => "!!seq",
            _ => "!!map",
        };
        return string.Create(CultureInfo.InvariantCulture, $"line {node.Line}: cannot unmarshal {described} into {goType}");
    }

    private static string? DecodeScalar(GduYamlScalar scalar, GduSettingKind kind, string goType, out GduSettingValue value)
    {
        value = new GduSettingValue(false, 0, scalar.Text, []);
        bool decoded = kind switch
        {
            GduSettingKind.Bool => !scalar.Quoted && (TrueTexts.Contains(scalar.Text) || FalseTexts.Contains(scalar.Text)),
            GduSettingKind.Int => Tag(scalar) == "!!int" && GoStrconv.ParseInt(scalar.Text.Replace("_", "", StringComparison.Ordinal), out _) is null,
            GduSettingKind.String => true,
            _ => false,
        };
        if (!decoded)
        {
            return Mismatch(scalar, goType);
        }

        GoStrconv.ParseInt(scalar.Text.Replace("_", "", StringComparison.Ordinal), out long number);
        value = value with { Bool = TrueTexts.Contains(scalar.Text), Int = number };
        return null;
    }

    private static string? DecodeList(GduYamlSequence sequence, out GduSettingValue value)
    {
        List<string> items = [];
        value = new GduSettingValue(false, 0, "", items);
        foreach (GduYamlNode item in sequence.Items)
        {
            string? error = Decode(item, GduSettingKind.String, "string", out GduSettingValue text);
            if (error is not null)
            {
                return error;
            }

            items.Add(text.Text);
        }

        return null;
    }

    private static string Tag(GduYamlScalar scalar)
    {
        if (scalar.Quoted)
        {
            return "!!str";
        }

        if (scalar.IsNull)
        {
            return "!!null";
        }

        if (Bools.Contains(scalar.Text))
        {
            return "!!bool";
        }

        if (GoStrconv.ParseInt(scalar.Text.Replace("_", "", StringComparison.Ordinal), out _) is null)
        {
            return "!!int";
        }

        return FloatPattern().IsMatch(scalar.Text) ? "!!float" : "!!str";
    }

    private static string Shorten(string text) => text.Length > 10 ? text[..7] + "..." : text;

    [GeneratedRegex(@"^[-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?$|^[-+]?\.(inf|Inf|INF)$|^\.(nan|NaN|NAN)$")]
    private static partial Regex FloatPattern();
}
