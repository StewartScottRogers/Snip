namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Miller's <c>fmtnum</c> and <c>fmtifnum</c>, ported from <c>pkg/bifs/strings.go</c>: a map or array
/// is formatted value by value; an int, float or boolean (as 0 or 1) is formatted with a string format;
/// an absent operand gives absent where Miller's disposition table says so; anything else is an error,
/// which <c>fmtifnum</c> turns back into its input. Each number met with a format that has no <c>%</c> or more than
/// one also prints a line on standard output, as Miller's <c>GetFormatter</c> does.
/// </summary>
internal static class NumberFormatFunctions
{
    /// <summary>Adds <c>fmtnum</c> and <c>fmtifnum</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("fmtnum", call => FormatNumber(call.Arguments[0], call.Arguments[1], call.Context.StandardOutput));
        registry.Register("fmtifnum", call => FormatIfNumber(call.Arguments[0], call.Arguments[1], call.Context.StandardOutput));
    }

    private static MillerValue FormatNumber(MillerValue input, MillerValue format, TextWriter standardOutput) =>
        input.Kind is MillerValueKind.Map or MillerValueKind.Array
            ? Recurse(input, element => FormatNumber(element, format, standardOutput))
            : FormatScalar(input, format, standardOutput);

    private static MillerValue FormatIfNumber(MillerValue input, MillerValue format, TextWriter standardOutput)
    {
        if (input.Kind is MillerValueKind.Map or MillerValueKind.Array)
        {
            return Recurse(input, element => FormatIfNumber(element, format, standardOutput));
        }

        MillerValue output = FormatScalar(input, format, standardOutput);
        return output.Kind == MillerValueKind.Error ? input : output;
    }

    private static MillerValue FormatScalar(MillerValue input, MillerValue format, TextWriter standardOutput)
    {
        if (IsAbsentResult(input, format))
        {
            return MillerValue.Absent;
        }

        return format.Kind == MillerValueKind.String && IsFormattable(input) ? FormatWith(input, format.OutputText, standardOutput) : MillerValue.Error;
    }

    private static bool IsFormattable(MillerValue input) => input.Kind is MillerValueKind.Int or MillerValueKind.Float or MillerValueKind.Boolean;

    private static MillerValue FormatWith(MillerValue input, string userFormat, TextWriter standardOutput)
    {
        MillerNumberFormat? formatter = MillerNumberFormat.TryCreate(userFormat);
        if (formatter is null)
        {
            standardOutput.Write(MillerNumberFormat.DescribeUnhandled(userFormat) + "\n");
            return MillerValue.Error;
        }

        MillerValue number = input.Kind == MillerValueKind.Boolean ? MillerValue.FromInt(input.BooleanValue ? 1 : 0) : input;
        return formatter.Format(number);
    }

    /// <summary>Miller's <c>fmtnum_dispositions</c> cells that hold <c>_absn</c>.</summary>
    private static bool IsAbsentResult(MillerValue input, MillerValue format) =>
        (format.Kind == MillerValueKind.Absent && !IsErrorOrFunct(input))
        || (input.Kind == MillerValueKind.Absent && format.Kind is MillerValueKind.Int or MillerValueKind.Float or MillerValueKind.Empty or MillerValueKind.String);

    private static bool IsErrorOrFunct(MillerValue input) => input.Kind is MillerValueKind.Error or MillerValueKind.Function;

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
