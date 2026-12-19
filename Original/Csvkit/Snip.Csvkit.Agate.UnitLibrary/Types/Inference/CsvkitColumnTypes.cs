using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Inference;

/// <summary>csvkit 2.2.0's <c>CSVKitUtility.get_column_types</c> (<c>csvkit/cli.py</c>, lines 352-389).</summary>
public static class CsvkitColumnTypes
{
    private const int QuoteNonNumeric = 2;

    /// <summary>
    /// Ports <c>get_column_types</c>: the null values from <c>--blanks</c> and <c>--null-value</c>; under
    /// <c>--no-inference</c> only <c>Text</c>; under <c>--out-quoting 2</c> <c>Number</c> then <c>Text</c>;
    /// otherwise <c>Boolean</c>, <c>TimeDelta</c>, <c>Date</c>, <c>DateTime</c> and <c>Text</c>, with
    /// <c>Number</c> inserted before <c>Text</c> under <c>--datetime-format</c>, before <c>DateTime</c> under
    /// <c>--date-format</c>, and after <c>Boolean</c> otherwise ("In order to parse dates like 20010101").
    /// </summary>
    /// <param name="arguments">The parsed arguments.</param>
    /// <param name="timeProvider">The clock <c>Date</c> and <c>DateTime</c> read; the system clock when omitted.</param>
    /// <returns><c>agate.TypeTester(types=types)</c>.</returns>
    public static AgateTypeTester Get(CsvkitTypeArguments arguments, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        IReadOnlyList<string> nullValues = AgateNullValues.FromCsvkitArguments(arguments.Blanks, arguments.NullValues ?? []);
        AgateText textType = new(nullValues: nullValues);
        List<AgateDataType> types = arguments.NoInference
            ? [textType]
            : InferredTypes(arguments, nullValues, textType, timeProvider);
        return new AgateTypeTester(types: types);
    }

    /// <summary>Lines 364-387: the types tested when inference is on.</summary>
    private static List<AgateDataType> InferredTypes(
        CsvkitTypeArguments arguments, IReadOnlyList<string> nullValues, AgateText textType, TimeProvider? timeProvider)
    {
        AgateNumber numberType = new(locale: arguments.Locale, noLeadingZeroes: arguments.NoLeadingZeroes, nullValues: nullValues);
        if (arguments.OutQuoting == QuoteNonNumeric)
        {
            return [numberType, textType];
        }

        List<AgateDataType> types =
        [
            new AgateBoolean(nullValues: nullValues),
            new AgateTimeDelta(nullValues),
            new AgateDate(arguments.DateFormat, nullValues, timeProvider),
            new AgateDateTime(arguments.DatetimeFormat, nullValues, timeProvider),
            textType,
        ];
        types.Insert(NumberIndex(arguments, types.Count), numberType);
        return types;
    }

    /// <summary>Lines 381-387: <c>insert(-1, ...)</c>, <c>insert(-2, ...)</c> or <c>insert(1, ...)</c>.</summary>
    private static int NumberIndex(CsvkitTypeArguments arguments, int count)
    {
        if (!string.IsNullOrEmpty(arguments.DatetimeFormat))
        {
            return count - 1;
        }

        return string.IsNullOrEmpty(arguments.DateFormat) ? 1 : count - 2;
    }
}
