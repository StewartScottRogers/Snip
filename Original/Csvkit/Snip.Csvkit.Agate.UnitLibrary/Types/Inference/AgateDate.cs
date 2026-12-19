using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.ParseDateTimeNlp;
using Snip.Csvkit.Agate.Types.Strptime;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Inference;

/// <summary>agate's <c>Date</c> data type (<c>agate/data_types/date.py</c>), casting to <see cref="PythonDate"/>.</summary>
/// <remarks>
/// <c>Date</c>'s <c>locale</c> argument, which switches <c>LC_TIME</c> around <c>strptime</c>, is left out:
/// csvkit's <c>get_column_types</c> never passes one, so it is always None.
/// </remarks>
public sealed class AgateDate : AgateDataType
{
    private static readonly string[] FormatErrors = ["ValueError", "TypeError"];
    private static readonly string[] ParseErrors = ["TypeError", "ValueError", "OverflowError"];

    private readonly ParseDateTimeCalendar parser;

    /// <summary>
    /// Ports <c>Date.__init__</c> (date.py, lines 23-30): keeps the format and builds
    /// <c>parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE)</c>.
    /// </summary>
    /// <param name="dateFormat">The <c>strptime</c> format, or <see langword="null"/> to parse natural language.</param>
    /// <param name="nullValues">The null values, or <see langword="null"/> for <see cref="AgateNullValues.Default"/>.</param>
    /// <param name="timeProvider">The clock parsedatetime's <c>time.localtime()</c> reads; the system clock when omitted.</param>
    public AgateDate(string? dateFormat = null, IEnumerable<string>? nullValues = null, TimeProvider? timeProvider = null)
        : base(nullValues)
    {
        DateFormat = dateFormat;
        parser = new ParseDateTimeCalendar(
            new ParseDateTimeConstants(timeProvider ?? TimeProvider.System), ParseDateTimeCalendar.VersionContextStyle);
    }

    /// <summary>Gets <c>ZERO_DT</c> (date.py, line 9): <c>datetime.combine(date.min, time.min)</c>, 0001-01-01 00:00.</summary>
    public static DateTime ZeroDT { get; } = DateTime.MinValue;

    /// <summary>Gets the <c>strptime</c> format (<c>date_format</c>), or <see langword="null"/>.</summary>
    public string? DateFormat { get; }

    /// <summary>
    /// Ports <c>Date.cast</c> for a string (date.py, lines 52-96): strip; a null value is <c>None</c>; with a
    /// format, <c>datetime.strptime(d, date_format).date()</c>; otherwise <c>nlp(d, sourceTime=ZERO_DT)</c> must
    /// give exactly one match spanning the whole text, with a date and no time.
    /// </summary>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns>A <see cref="PythonDate"/>, or <see langword="null"/> for <c>None</c>.</returns>
    /// <exception cref="AgateCastException">The text is not a date.</exception>
    /// <exception cref="PythonException">What <c>strptime</c> or <c>nlp</c> raises that agate does not catch.</exception>
    public override object? Cast(string? value)
    {
        if (value is null)
        {
            return null;
        }

        string d = PythonStrings.Strip(value);
        if (IsNullValue(PythonStrings.Lower(d)))
        {
            return null;
        }

        return string.IsNullOrEmpty(DateFormat) ? CastNaturalLanguage(d) : CastFormatted(d, DateFormat);
    }

    /// <summary>Lines 72-86: <c>datetime.strptime</c>, its <c>ValueError</c> and <c>TypeError</c> a <c>CastError</c>.</summary>
    private static PythonDate CastFormatted(string d, string dateFormat)
    {
        try
        {
            return new PythonDate(DateOnly.FromDateTime(PythonStrptime.ParseDateTime(d, dateFormat).Value));
        }
        catch (PythonException caught)
        {
            throw PythonExceptClause.Replace(caught, FormatErrors, DoesNotMatch(d));
        }
    }

    /// <summary>
    /// Lines 88-96: <c>(value, ctx, _, _, matched_text), = nlp(...)</c> raises <c>TypeError</c> for None and
    /// <c>ValueError</c> for other than one match, which lines 90-91 make a <c>CastError</c>.
    /// </summary>
    private PythonDate CastNaturalLanguage(string d)
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? matches;
        try
        {
            matches = parser.Nlp(d, ZeroDT);
        }
        catch (PythonException caught)
        {
            throw PythonExceptClause.Replace(caught, ParseErrors, DoesNotMatch(d));
        }

        if (matches is not { Count: 1 })
        {
            throw DoesNotMatch(d);
        }

        ParseDateTimeNlpMatch match = matches[0];
        if (match.MatchedText == d && match.Context.HasDate && !match.Context.HasTime)
        {
            return new PythonDate(DateOnly.FromDateTime(match.Value));
        }

        throw new AgateCastException($"Can not parse value \"{d}\" as date.");
    }

    private static AgateCastException DoesNotMatch(string d) => new($"Value \"{d}\" does not match date format.");
}
