using System.Globalization;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Miller's <c>joink</c>, <c>joinv</c> and <c>joinkv</c>, ported from <c>pkg/bifs/collections.go</c>:
/// a map's keys, values or pairs (an array's 1-up indices for keys) joined with separators. A
/// separator must be a non-empty string (<c>joinv</c>'s may be empty) and the first argument a map or array.
/// </summary>
internal static class JoinFunctions
{
    /// <summary>Adds <c>joink</c>, <c>joinv</c> and <c>joinkv</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("joink", call => JoinKeys(call.Arguments[0], call.Arguments[1]));
        registry.Register("joinv", call => JoinValues(call.Arguments[0], call.Arguments[1]));
        registry.Register("joinkv", call => JoinPairs(call.Arguments[0], call.Arguments[1], call.Arguments[2]));
    }

    private static MillerValue JoinKeys(MillerValue collection, MillerValue separator) =>
        separator.Kind == MillerValueKind.String
            ? Join(collection, separator.OutputText, (key, _) => key)
            : MillerValue.Error;

    private static MillerValue JoinValues(MillerValue collection, MillerValue separator) =>
        separator.Kind is MillerValueKind.String or MillerValueKind.Empty
            ? Join(collection, separator.OutputText, (_, value) => MillerValueText.Format(value))
            : MillerValue.Error;

    private static MillerValue JoinPairs(MillerValue collection, MillerValue pairSeparator, MillerValue fieldSeparator)
    {
        if (pairSeparator.Kind != MillerValueKind.String || fieldSeparator.Kind != MillerValueKind.String)
        {
            return MillerValue.Error;
        }

        string pair = pairSeparator.OutputText;
        return Join(collection, fieldSeparator.OutputText, (key, value) => key + pair + MillerValueText.Format(value));
    }

    private static MillerValue Join(MillerValue collection, string separator, Func<string, MillerValue, string> writeEntry)
    {
        IEnumerable<KeyValuePair<string, MillerValue>>? entries = collection.Kind switch
        {
            MillerValueKind.Map => collection.MapValue,
            MillerValueKind.Array => collection.ArrayValue.Select((element, index) =>
                KeyValuePair.Create((index + 1).ToString(CultureInfo.InvariantCulture), element)),
            _ => null,
        };
        return entries is null
            ? MillerValue.Error
            : MillerValue.FromString(string.Join(separator, entries.Select(entry => writeEntry(entry.Key, entry.Value))));
    }
}
