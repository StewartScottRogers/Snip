using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>
/// Tells the texts that read as something other than text when they stand without quotes, as mlr's YAML library decides
/// (<c>resolve</c> in <c>resolve.go</c>, <c>isBase60Float</c> and <c>isOldBool</c> in <c>encode.go</c> of
/// <c>go.yaml.in/yaml/v3</c> 3.0.6, Apache-2.0): null, booleans (YAML 1.1's too), numbers, timestamps and the merge key.
/// </summary>
internal static class YamlImplicitTypes
{
    private const string NumberStarts = "+-0123456789";

    private static readonly HashSet<string> Words = new(
        ("~ null Null NULL true True TRUE false False FALSE <<"
            + " .nan .NaN .NAN .inf .Inf .INF +.inf +.Inf +.INF -.inf -.Inf -.INF"
            + " y Y yes Yes YES on On ON n N no No NO off Off OFF").Split(' '),
        StringComparer.Ordinal);

    // After a leading point Go's own rule for underscores holds: between two digits only.
    private static readonly Regex PointFirst = new(@"\A\.[0-9]+(?:_[0-9]+)*(?:[eE][-+]?[0-9]+(?:_[0-9]+)*)?\z", RegexOptions.CultureInvariant);

    private static readonly Regex Decimal = new(@"\A[-+]?(?:\.[0-9]+|[0-9]+(?:\.[0-9]*)?)(?:[eE][-+]?[0-9]+)?\z", RegexOptions.CultureInvariant);

    private static readonly Regex Hexadecimal = new(@"\A(?<sign>[-+]?)0[xX](?<digits>[0-9a-fA-F]+)\z", RegexOptions.CultureInvariant);

    // The library also takes a sign after a lower-case 0b or 0o.
    private static readonly Regex Binary = new(@"\A(?:(?<sign>[-+]?)0[bB]|0b(?<sign>[-+]))(?<digits>[01]+)\z", RegexOptions.CultureInvariant);

    private static readonly Regex Octal = new(@"\A(?:(?<sign>[-+]?)0[oO]|0o(?<sign>[-+]))(?<digits>[0-7]+)\z", RegexOptions.CultureInvariant);

    private static readonly Regex Base60 = new(@"\A[-+]?[0-9][0-9_]*(?::[0-5]?[0-9])+(?:\.[0-9_]*)?\z", RegexOptions.CultureInvariant);

    /// <summary>Tells whether a text needs quotes to be read back as text.</summary>
    /// <param name="text">The text, not empty.</param>
    /// <returns><see langword="true"/> when the text without quotes reads as another type.</returns>
    public static bool ReadsAsAnotherType(string text) =>
        Words.Contains(text) || (text[0] == '.' ? IsPointFirstFloat(text) : NumberStarts.Contains(text[0], StringComparison.Ordinal) && IsNumberOrTimestamp(text));

    private static bool IsPointFirstFloat(string text) => PointFirst.IsMatch(text) && IsFiniteDecimal(WithoutUnderscores(text));

    private static bool IsNumberOrTimestamp(string text) => IsNumber(WithoutUnderscores(text)) || YamlTimestampText.IsMatch(text) || Base60.IsMatch(text);

    private static string WithoutUnderscores(string text) => text.Replace("_", string.Empty, StringComparison.Ordinal);

    private static bool IsNumber(string text) =>
        IsFiniteDecimal(text) || IsInteger(Hexadecimal.Match(text), 16) || IsInteger(Binary.Match(text), 2) || IsInteger(Octal.Match(text), 8);

    // A number out of a float's range stays text.
    private static bool IsFiniteDecimal(string text) =>
        Decimal.IsMatch(text) && double.IsFinite(double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture));

    // A signed number must fit 64 bits with its sign; one without a sign may use all 64.
    private static bool IsInteger(Match match, int numberBase)
    {
        string digits = match.Groups["digits"].Value.TrimStart('0');
        if (!match.Success || digits.Length > 64)
        {
            return false;
        }

        BigInteger magnitude = digits.Aggregate(BigInteger.Zero, (value, digit) => (value * numberBase) + Convert.ToInt32(digit.ToString(), 16));
        return match.Groups["sign"].Value switch
        {
            "-" => magnitude <= BigInteger.One << 63,
            "+" => magnitude <= long.MaxValue,
            _ => magnitude <= ulong.MaxValue,
        };
    }
}
