using System.Globalization;

namespace Snip.Gdu.Options;

/// <summary>
/// yaml.v3's decoding of one node into a Go bool, int, string or []string, with its error text
/// (<c>line 1: cannot unmarshal !!str `x` into int</c>).
/// </summary>
internal static class GduYamlDecoder
{
    private const double TwoToThe63 = 9223372036854775808d;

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
        long number = 0;
        bool decoded = kind switch
        {
            GduSettingKind.Bool => !scalar.Quoted && (TrueTexts.Contains(scalar.Text) || FalseTexts.Contains(scalar.Text)),
            GduSettingKind.Int => TryDecodeInt(scalar, out number),
            GduSettingKind.String => true,
            _ => false,
        };
        value = new GduSettingValue(TrueTexts.Contains(scalar.Text), number, scalar.Text, []);
        return decoded ? null : Mismatch(scalar, goType);
    }

    /// <summary>
    /// yaml.v3's decoding into a Go int: an <c>!!int</c> that fits, or an <c>!!float</c> no greater
    /// than the largest int, truncated (<c>1.5</c> is 1) as Go's conversion on amd64 does.
    /// </summary>
    private static bool TryDecodeInt(GduYamlScalar scalar, out long number)
    {
        number = 0;
        string tag = Tag(scalar);
        string plain = WithoutUnderscores(scalar.Text);
        if (tag == "!!int")
        {
            return GoStrconv.ParseInt(plain, out number) is null;
        }

        if (tag != "!!float" || !GduYamlFloat.TryParse(plain, out double real) || !(real <= long.MaxValue))
        {
            return false;
        }

        // amd64 turns a float too large for an int64 (2^63 itself passes the check above) into its smallest value.
        number = real >= TwoToThe63 ? long.MinValue : (long)real;
        return true;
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

    /// <summary>The tag yaml.v3 resolves a non-null scalar to.</summary>
    private static string Tag(GduYamlScalar scalar) => scalar.Quoted ? "!!str" : PlainTag(scalar.Text);

    private static string PlainTag(string text)
    {
        if (Bools.Contains(text))
        {
            return "!!bool";
        }

        return GduYamlTimestamp.IsTimestamp(text) ? "!!timestamp" : NumberTag(WithoutUnderscores(text));
    }

    private static string NumberTag(string plain)
    {
        if (GoStrconv.ParseInt(plain, out _) is null || GoStrconv.IsUnsignedInt(plain))
        {
            return "!!int";
        }

        return GduYamlFloat.TryParse(plain, out _) ? "!!float" : "!!str";
    }

    private static string WithoutUnderscores(string text) => text.Replace("_", "", StringComparison.Ordinal);

    private static string Shorten(string text) => text.Length > 10 ? text[..7] + "..." : text;
}
