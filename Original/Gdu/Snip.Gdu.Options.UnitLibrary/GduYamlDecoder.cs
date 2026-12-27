using System.Globalization;
using System.Runtime.InteropServices;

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
        value = GduSettingValue.Zero;
        return node switch
        {
            GduYamlScalar { IsNull: true } => null,
            GduYamlScalar scalar => DecodeScalar(scalar, kind, goType, out value),
            GduYamlSequence sequence when kind == GduSettingKind.StringList => DecodeList(sequence, out value),
            _ => Mismatch(node, goType),
        };
    }

    /// <summary>Whether <paramref name="text"/> is a bool, in YAML 1.2 or 1.1.</summary>
    public static bool IsBool(string text) => TrueTexts.Contains(text) || FalseTexts.Contains(text);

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
            GduSettingKind.Bool => !scalar.Quoted && IsBool(scalar.Text),
            GduSettingKind.Int => TryDecodeInt(scalar, out number),
            GduSettingKind.String => true,
            _ => false,
        };
        value = new GduSettingValue(TrueTexts.Contains(scalar.Text), number, scalar.Text, []);
        return decoded ? null : Mismatch(scalar, goType);
    }

    /// <summary>
    /// yaml.v3's decoding into a Go int: an <c>!!int</c> that fits, or an <c>!!float</c> no greater
    /// than the largest int, truncated (<c>1.5</c> is 1) as Go's conversion does on the processor it runs on.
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

        number = TruncateFloat(real, RuntimeInformation.ProcessArchitecture);
        return true;
    }

    /// <summary>
    /// Go's conversion of a float no greater than the largest int to an int64. 2^63 itself passes that
    /// check: arm64 gives the largest int64 for it, and x64 the smallest.
    /// </summary>
    internal static long TruncateFloat(double real, Architecture architecture) =>
        architecture != Architecture.Arm64 && real >= TwoToThe63 ? long.MinValue : (long)real;

    // yaml.v3 leaves a null out of a []string.
    private static string? DecodeList(GduYamlSequence sequence, out GduSettingValue value)
    {
        List<string> items = [];
        value = GduSettingValue.Zero with { List = items };
        foreach (GduYamlNode item in sequence.Items.Where(item => item is not GduYamlScalar { IsNull: true }))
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

    /// <summary>Whether yaml.v3 reads <paramref name="text"/>, written plain, as that string and not as null, a bool, a number, a time or a merge key.</summary>
    public static bool IsStringWhenPlain(string text) => PlainTag(text) == "!!str" && text != "<<" && !new GduYamlScalar(text, false, 0).IsNull;

    /// <summary>The tag yaml.v3 resolves a non-null scalar to.</summary>
    private static string Tag(GduYamlScalar scalar) => scalar.Quoted ? "!!str" : PlainTag(scalar.Text);

    private static string PlainTag(string text)
    {
        if (Bools.Contains(text))
        {
            return "!!bool";
        }

        if (GduYamlTimestamp.IsTimestamp(text))
        {
            return "!!timestamp";
        }

        // An underscore between digits is left out, but a text that starts with one is no number.
        return NumberTag(text.StartsWith('_') ? text : WithoutUnderscores(text));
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
