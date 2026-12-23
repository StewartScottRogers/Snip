using System.Globalization;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>A decoded scalar: Miller's value for it, its text as a map key, and how Go writes and orders it in an error.</summary>
internal sealed class YamlScalarValue : YamlValue
{
    private const string NullSyntax = "interface {}(nil)";

    private readonly string? goSyntax;

    private YamlScalarValue(YamlScalarKind kind, MillerValue value, string keyText, string? goSyntax = null)
    {
        this.Kind = kind;
        this.Value = value;
        this.KeyText = keyText;
        this.goSyntax = goSyntax;
    }

    /// <summary>Gets null.</summary>
    public static YamlScalarValue Null { get; } = new(YamlScalarKind.Null, MillerValue.Null, "<nil>", NullSyntax);

    /// <summary>Gets what the scalar was read as.</summary>
    public YamlScalarKind Kind { get; }

    /// <summary>Gets Miller's value for the scalar.</summary>
    public MillerValue Value { get; }

    /// <summary>Gets the field name the scalar gives as a map key.</summary>
    public string KeyText { get; }

    /// <summary>Gets the number that orders whole numbers, booleans and timestamps; 0 for other kinds.</summary>
    public Int128 Whole { get; private init; }

    /// <summary>Gets the number that orders floats; 0 for other kinds.</summary>
    public double Real { get; private init; }

    /// <summary>Gets the scalar as Go's <c>%#v</c> writes it.</summary>
    public string GoSyntax => this.goSyntax ?? GoQuotedText.Quote(this.KeyText);

    /// <summary>Makes text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The scalar.</returns>
    public static YamlScalarValue FromText(string text) => new(YamlScalarKind.Text, MillerValue.FromString(text), text);

    /// <summary>Makes a boolean.</summary>
    /// <param name="value">The boolean.</param>
    /// <returns>The scalar.</returns>
    public static YamlScalarValue FromBoolean(bool value)
    {
        MillerValue boolean = MillerValue.FromBoolean(value);
        return new(YamlScalarKind.Boolean, boolean, boolean.OutputText, boolean.OutputText) { Whole = value ? 1 : 0 };
    }

    /// <summary>Makes a signed whole number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The scalar.</returns>
    public static YamlScalarValue FromInteger(long value)
    {
        MillerValue integer = MillerValue.FromInt(value);
        return new(YamlScalarKind.Integer, integer, integer.OutputText, integer.OutputText) { Whole = value };
    }

    /// <summary>Makes a whole number too large for a signed one, which Miller takes as a float.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The scalar.</returns>
    public static YamlScalarValue FromUnsignedInteger(ulong value) => new(
        YamlScalarKind.UnsignedInteger,
        MillerValue.FromFloat(value),
        value.ToString(CultureInfo.InvariantCulture),
        string.Create(CultureInfo.InvariantCulture, $"0x{value:x}"))
    { Whole = value };

    /// <summary>Makes a floating-point number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The scalar.</returns>
    public static YamlScalarValue FromFloat(double value)
    {
        string text = GoGeneralNumber(value);
        return new(YamlScalarKind.Float, MillerValue.FromFloat(value), text, text) { Real = value };
    }

    /// <summary>Makes a timestamp, which Miller takes as text.</summary>
    /// <param name="text">The timestamp as Go prints it, such as <c>2020-01-01 00:00:00 +0000 UTC</c>.</param>
    /// <param name="goSyntax">The timestamp as Go's <c>%#v</c> writes it.</param>
    /// <param name="order">The number that orders timestamps.</param>
    /// <returns>The scalar.</returns>
    public static YamlScalarValue FromTimestamp(string text, string goSyntax, Int128 order) =>
        new(YamlScalarKind.Timestamp, MillerValue.FromString(text), text, goSyntax) { Whole = order };

    // Go's %g: the shortest digits, with an exponent below 1e-4 and from 1e6 up.
    private static string GoGeneralNumber(double value)
    {
        string fixedText = MillerNumberFormatter.FormatFloat(value);
        return IsWrittenInFull(value) ? fixedText : WithExponent(value, fixedText);
    }

    private static bool IsWrittenInFull(double value) => !double.IsFinite(value) || Math.Abs(value) is 0 or (>= 1e-4 and < 1e6);

    private static string WithExponent(double value, string fixedText)
    {
        string sign = value < 0 ? "-" : string.Empty;
        string[] parts = fixedText[sign.Length..].Split('.');
        int exponent = Math.Abs(value) >= 1 ? parts[0].Length - 1 : parts[1].TrimStart('0').Length - parts[1].Length - 1;
        string digits = string.Concat(parts).Trim('0');
        string fraction = digits.Length > 1 ? "." + digits[1..] : string.Empty;
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{digits[0]}{fraction}e{exponent:+00;-00}");
    }
}
