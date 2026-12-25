using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Miller's <c>boolean</c>, <c>float</c>, <c>int</c> (with an optional base), <c>string</c> and
/// <c>hexfmt</c>, ported from <c>pkg/bifs/types.go</c> and <c>pkg/bifs/strings.go</c>: for the casts, empty,
/// absent and JSON null pass through, a string is read as Go reads it, and a map, an array or an error is an error.
/// </summary>
internal static class TypeCastFunctions
{
    private const double TwoToThe63 = 9223372036854775808.0;

    /// <summary>Adds <c>boolean</c>, <c>float</c>, <c>int</c>, <c>string</c> and <c>hexfmt</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("boolean", call => ToBoolean(call.Arguments[0]));
        registry.Register("float", call => ToFloat(call.Arguments[0]));
        registry.Register("int", call => call.Arguments.Count == 1 ? ToInt(call.Arguments[0]) : ToIntWithBase(call.Arguments[0], call.Arguments[1]));
        registry.Register("string", call => ToString(call.Arguments[0]));
        registry.Register("hexfmt", call => ToHex(call.Arguments[0]));
    }

    /// <summary>Converts a float to an int as Go's <c>int64(f)</c> does on amd64: NaN and values out of range give the most negative int.</summary>
    /// <param name="value">The float.</param>
    /// <returns>The int, truncated toward zero.</returns>
    public static long TruncateToInt(double value) =>
        value is >= -TwoToThe63 and < TwoToThe63 ? (long)value : long.MinValue;

    /// <summary>Miller's <c>BIF_string</c>: bytes are read back as UTF-8 text, anything else is written as it prints.</summary>
    private static MillerValue ToString(MillerValue input) =>
        MillerValue.FromString(input.Kind == MillerValueKind.Bytes ? MillerTextEncoding.Instance.GetString(input.BytesValue.Span) : MillerValueText.Format(input));

    private static MillerValue ToBoolean(MillerValue input) => input.Kind switch
    {
        MillerValueKind.Int => MillerValue.FromBoolean(input.IntValue != 0),
        MillerValueKind.Float => MillerValue.FromBoolean(input.FloatValue != 0.0),
        MillerValueKind.String => BooleanFromText(input),
        _ => SameOrNull(input, MillerValueKind.Boolean) ?? MillerError.UnacceptableTypes("boolean", input),
    };

    private static MillerValue BooleanFromText(MillerValue input) => input.OutputText switch
    {
        "true" => MillerValue.True,
        "false" => MillerValue.False,
        _ => MillerError.UnacceptableValue("boolean", input),
    };

    private static MillerValue ToFloat(MillerValue input) => input.Kind switch
    {
        MillerValueKind.Int => MillerValue.FromFloat(input.IntValue),
        MillerValueKind.Boolean => MillerValue.FromFloat(input.BooleanValue ? 1.0 : 0.0),
        MillerValueKind.String => FloatFromText(input),
        _ => SameOrNull(input, MillerValueKind.Float) ?? MillerError.UnacceptableTypes("float", input),
    };

    private static MillerValue FloatFromText(MillerValue input) =>
        MillerFloatText.TryParse(input.OutputText, out double value) ? MillerValue.FromFloat(value) : MillerError.UnacceptableValue("float", input);

    private static MillerValue ToInt(MillerValue input) =>
        input.Kind == MillerValueKind.Int ? input : ToIntFromOther(input, 0) ?? MillerError.UnacceptableTypes("int", input);

    private static MillerValue ToIntWithBase(MillerValue input, MillerValue numberBase)
    {
        if (numberBase.Kind != MillerValueKind.Int)
        {
            return MillerError.UnacceptableTypes("int", input, numberBase);
        }

        return input.Kind == MillerValueKind.Int ? MillerValue.FromInt(input.IntValue) : ToIntFromOther(input, numberBase.IntValue) ?? MillerError.UnacceptableTypes("int", input, numberBase);
    }

    private static MillerValue? ToIntFromOther(MillerValue input, long numberBase) => input.Kind switch
    {
        MillerValueKind.Float => MillerValue.FromInt(TruncateToInt(input.FloatValue)),
        MillerValueKind.Boolean => MillerValue.FromInt(input.BooleanValue ? 1 : 0),
        MillerValueKind.String => MillerIntegerText.TryParse(input.OutputText, numberBase, out long value) ? MillerValue.FromInt(value) : MillerError.UnacceptableValue("int", input),
        _ => SameOrNull(input, MillerValueKind.Int),
    };

    /// <summary>Miller's <c>_1u___</c>, <c>_void1</c>, <c>_absn1</c> and <c>_null1</c>: a value already of the target type, empty, absent and JSON null come back unchanged.</summary>
    private static MillerValue? SameOrNull(MillerValue input, MillerValueKind target) =>
        input.Kind == target || input.Kind is MillerValueKind.Empty or MillerValueKind.Absent or MillerValueKind.Null ? input : null;

    private static MillerValue ToHex(MillerValue input) =>
        input.Kind == MillerValueKind.Int
            ? MillerValue.FromString("0x" + unchecked((ulong)input.IntValue).ToString("x", CultureInfo.InvariantCulture))
            : input;
}
