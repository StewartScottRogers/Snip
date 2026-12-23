using System.Globalization;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Miller's <c>splita</c>, <c>splitax</c>, <c>splitnv</c>, <c>splitnvx</c>, <c>splitkv</c> and
/// <c>splitkvx</c>, ported from <c>pkg/bifs/collections.go</c>. The empty string splits to nothing;
/// the plain forms infer each piece's type as from data, the <c>x</c> forms keep strings.
/// </summary>
internal static class SplitFunctions
{
    private static readonly Func<string, MillerValue> Inferred = MillerValue.InferFromText;

    private static readonly Func<string, MillerValue> Kept = MillerValue.FromString;

    /// <summary>Adds the six split functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        RegisterArraySplits(registry);
        RegisterMapSplits(registry);
    }

    private static void RegisterArraySplits(MillerFunctionRegistry registry)
    {
        registry.Register("splita", call => SplitToArray(call.Arguments[0], call.Arguments[1], Inferred));
        registry.Register("splitax", call => SplitToArray(call.Arguments[0], call.Arguments[1], Kept));
    }

    private static void RegisterMapSplits(MillerFunctionRegistry registry)
    {
        registry.Register("splitnv", call => SplitToNumberedMap(call.Arguments[0], call.Arguments[1], Inferred));
        registry.Register("splitnvx", call => SplitToNumberedMap(call.Arguments[0], call.Arguments[1], Kept));
        registry.Register("splitkv", call => SplitToPairs(call.Arguments[0], call.Arguments[1], call.Arguments[2], Inferred));
        registry.Register("splitkvx", call => SplitToPairs(call.Arguments[0], call.Arguments[1], call.Arguments[2], Kept));
    }

    private static MillerValue SplitToArray(MillerValue input, MillerValue separator, Func<string, MillerValue> makeValue)
    {
        if (input.Kind is MillerValueKind.Absent or MillerValueKind.Error or MillerValueKind.Null)
        {
            return input;
        }

        string text = MillerValueText.Format(input);
        return separator.Kind == MillerValueKind.String
            ? MillerValue.FromArray([.. Split(text, separator.OutputText).Select(makeValue)])
            : MillerValue.Error;
    }

    private static MillerValue SplitToNumberedMap(MillerValue input, MillerValue separator, Func<string, MillerValue> makeValue)
    {
        if (!IsStringOrEmpty(input) || separator.Kind != MillerValueKind.String)
        {
            return MillerValue.Error;
        }

        MillerMap map = new();
        string[] fields = Split(input.OutputText, separator.OutputText);
        for (int index = 0; index < fields.Length; index++)
        {
            map.Put(OneUp(index), makeValue(fields[index]));
        }

        return MillerValue.FromMap(map);
    }

    private static MillerValue SplitToPairs(MillerValue input, MillerValue pairSeparator, MillerValue fieldSeparator, Func<string, MillerValue> makeValue)
    {
        if (!IsStringOrEmpty(input) || pairSeparator.Kind != MillerValueKind.String || fieldSeparator.Kind != MillerValueKind.String)
        {
            return MillerValue.Error;
        }

        MillerMap map = new();
        string[] fields = Split(input.OutputText, fieldSeparator.OutputText);
        for (int index = 0; index < fields.Length; index++)
        {
            string[] pair = fields[index].Split(pairSeparator.OutputText, 2);
            (string key, string value) = pair.Length == 1 ? (OneUp(index), pair[0]) : (pair[0], pair[1]);
            map.Put(key, makeValue(value));
        }

        return MillerValue.FromMap(map);
    }

    private static bool IsStringOrEmpty(MillerValue value) => value.Kind is MillerValueKind.String or MillerValueKind.Empty;

    /// <summary>Miller's <c>lib.SplitString</c>: the empty string splits to no pieces, not to one empty piece.</summary>
    private static string[] Split(string text, string separator) => text.Length == 0 ? [] : text.Split(separator);

    private static string OneUp(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);
}
