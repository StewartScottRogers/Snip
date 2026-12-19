using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.IsoDate;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.ParseDateTimeNlp;
using Snip.Csvkit.Agate.Types.Strptime;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Inference;

/// <summary>agate's <c>DateTime</c> data type (<c>agate/data_types/date_time.py</c>), casting to <see cref="PythonDateTime"/>.</summary>
/// <remarks>
/// <c>DateTime</c>'s <c>timezone</c> and <c>locale</c> arguments are left out: csvkit's
/// <c>get_column_types</c> passes neither, so both are always None.
/// </remarks>
public sealed class AgateDateTime : AgateDataType
{
    private static readonly string[] FormatErrors = ["ValueError", "TypeError"];

    private readonly ParseDateTimeCalendar parser;

    /// <summary>
    /// Ports <c>DateTime.__init__</c> (date_time.py, lines 24-36): keeps the format, takes today at midnight
    /// from <c>datetime.datetime.now()</c> as the source time, and builds
    /// <c>parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE)</c>.
    /// </summary>
    /// <param name="datetimeFormat">The <c>strptime</c> format, or <see langword="null"/> to parse natural language.</param>
    /// <param name="nullValues">The null values, or <see langword="null"/> for <see cref="AgateNullValues.Default"/>.</param>
    /// <param name="timeProvider">The clock <c>now()</c> and <c>time.localtime()</c> read; the system clock when omitted.</param>
    public AgateDateTime(string? datetimeFormat = null, IEnumerable<string>? nullValues = null, TimeProvider? timeProvider = null)
        : base(nullValues)
    {
        TimeProvider clock = timeProvider ?? TimeProvider.System;
        DatetimeFormat = datetimeFormat;
        SourceTime = clock.GetLocalNow().DateTime.Date;
        parser = new ParseDateTimeCalendar(new ParseDateTimeConstants(clock), ParseDateTimeCalendar.VersionContextStyle);
    }

    /// <summary>Gets the <c>strptime</c> format (<c>datetime_format</c>), or <see langword="null"/>.</summary>
    public string? DatetimeFormat { get; }

    /// <summary>Gets <c>_source_time</c>: the local date when the type was built, at midnight.</summary>
    public DateTime SourceTime { get; }

    /// <summary>
    /// Ports <c>DateTime.cast</c> for a string (date_time.py, lines 58-118): strip; a null value is
    /// <c>None</c>; with a format, <c>datetime.strptime</c>; otherwise a single <c>nlp</c> match spanning
    /// the whole text gives <c>parseDT</c>'s value (at midnight when it has no time), and anything else
    /// falls back to <c>isodate.parse_datetime</c>.
    /// </summary>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns>A <see cref="PythonDateTime"/>, or <see langword="null"/> for <c>None</c>.</returns>
    /// <exception cref="AgateCastException">The text is not a date and time.</exception>
    /// <exception cref="PythonException">What <c>strptime</c> or <c>parseDT</c> raises that agate does not catch.</exception>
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

        if (!string.IsNullOrEmpty(DatetimeFormat))
        {
            return CastFormatted(d, DatetimeFormat);
        }

        return CastNaturalLanguage(d) ?? CastIsoDateTime(d);
    }

    /// <summary>Lines 79-93: <c>datetime.strptime</c>, its <c>ValueError</c> and <c>TypeError</c> a <c>CastError</c>.</summary>
    private static PythonDateTime CastFormatted(string d, string datetimeFormat)
    {
        try
        {
            return PythonStrptime.ParseDateTime(d, datetimeFormat);
        }
        catch (PythonException caught)
        {
            throw PythonExceptClause.Replace(caught, FormatErrors, new AgateCastException($"Value \"{d}\" does not match date format."));
        }
    }

    /// <summary>Lines 111-116: <c>isodate.parse_datetime</c>, any exception a <c>CastError</c>.</summary>
    private static PythonDateTime CastIsoDateTime(string d)
    {
        try
        {
            return IsoDateTime.ParseDateTime(d);
        }
        catch (PythonException)
        {
            throw new AgateCastException($"Can not parse value \"{d}\" as datetime.");
        }
    }

    /// <summary>
    /// Lines 95-109: <c>(_, _, _, _, matched_text), = nlp(...)</c> under <c>except Exception</c>, so
    /// anything but one match leaves <c>matched_text</c> None and <c>parseDT</c> is not called. With one
    /// match, <c>parseDT</c> runs (its exceptions are not caught); the value is taken only when the match is
    /// the whole text and has a date.
    /// </summary>
    private PythonDateTime? CastNaturalLanguage(string d)
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? matches;
        try
        {
            matches = parser.Nlp(d, SourceTime);
        }
        catch (PythonException)
        {
            return null;
        }

        if (matches is not { Count: 1 })
        {
            return null;
        }

        (DateTime value, ParseDateTimeContext ctx) = parser.ParseDT(d, SourceTime);
        if (matches[0].MatchedText != d || !ctx.HasDate)
        {
            return null;
        }

        return new PythonDateTime(ctx.HasTime ? value : value.Date, null);
    }
}
