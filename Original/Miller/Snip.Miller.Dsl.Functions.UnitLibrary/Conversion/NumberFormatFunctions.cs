namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Miller's <c>fmtnum</c> and <c>fmtifnum</c>, ported from <c>pkg/bifs/strings.go</c>: a map or array
/// is formatted value by value; an int, float or boolean (as 0 or 1) is formatted with a string format;
/// an absent operand gives absent where Miller's disposition table says so; anything else is an error,
/// which <c>fmtifnum</c> turns back into its input.
/// </summary>
internal static class NumberFormatFunctions
{
    /// <summary>Adds <c>fmtnum</c> and <c>fmtifnum</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("fmtnum", call => FormatNumber(call.Arguments[0], call.Arguments[1]));
        registry.Register("fmtifnum", call => FormatIfNumber(call.Arguments[0], call.Arguments[1]));
    }

    private static MillerValue FormatNumber(MillerValue input, MillerValue format) =>
        input.Kind is MillerValueKind.Map or MillerValueKind.Array
            ? Recurse(input, element => FormatNumber(element, format))
            : FormatScalar(input, format);

    private static MillerValue FormatIfNumber(MillerValue input, MillerValue format)
    {
        if (input.Kind is MillerValueKind.Map or MillerValueKind.Array)
        {
            return Recurse(input, element => FormatIfNumber(element, format));
        }

        MillerValue output = FormatScalar(input, format);
        return output.Kind == MillerValueKind.Error ? input : output;
    }

    private static MillerValue FormatScalar(MillerValue input, MillerValue format)
    {
        if (IsAbsentResult(input, format))
        {
            return MillerValue.Absent;
        }

        return format.Kind == MillerValueKind.String && IsFormattable(input) ? FormatWith(input, format.OutputText) : MillerValue.Error;
    }

    private static bool IsFormattable(MillerValue input) => input.Kind is MillerValueKind.Int or MillerValueKind.Float or MillerValueKind.Boolean;

    private static MillerValue FormatWith(MillerValue input, string userFormat)
    {
        MillerNumberFormat? formatter = MillerNumberFormat.TryCreate(userFormat);
        MillerValue number = input.Kind == MillerValueKind.Boolean ? MillerValue.FromInt(input.BooleanValue ? 1 : 0) : input;
        return formatter is null ? MillerValue.Error : formatter.Format(number);
    }

    /// <summary>Miller's <c>fmtnum_dispositions</c> cells that hold <c>_absn</c>.</summary>
    private static bool IsAbsentResult(MillerValue input, MillerValue format) =>
        (format.Kind == MillerValueKind.Absent && input.Kind != MillerValueKind.Error)
        || (input.Kind == MillerValueKind.Absent && format.Kind is MillerValueKind.Int or MillerValueKind.Float or MillerValueKind.Empty or MillerValueKind.String);

    private static MillerValue Recurse(MillerValue collection, Func<MillerValue, MillerValue> format)
    {
        if (collection.Kind == MillerValueKind.Array)
        {
            return MillerValue.FromArray([.. collection.ArrayValue.Select(format)]);
        }

        MillerMap map = new();
        foreach (KeyValuePair<string, MillerValue> entry in collection.MapValue)
        {
            map.Put(entry.Key, format(entry.Value));
        }

        return MillerValue.FromMap(map);
    }
}
