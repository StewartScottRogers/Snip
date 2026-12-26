using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>parsedatetime 2.6's <c>Calendar.parseDT</c> and <c>Calendar.parse</c> (<c>__init__.py</c> lines 1730-1869).</summary>
public sealed partial class ParseDateTimeCalendar
{
    /// <summary>Line 1817: <c>re.sub(r'(\w)\.(\s)', r'\1\2', ...)</c>, a full stop after a word character.</summary>
    private static readonly Regex WordFullStop = new(PythonRegexPattern.ToDotNet(@"(\w)\.(\s)"), RegexOptions.CultureInvariant);

    /// <summary>Line 1818: <c>re.sub(r'(\w)[\'"](\s|$)', r'\1 \2', ...)</c>, a closing quote.</summary>
    private static readonly Regex ClosingQuote = new(PythonRegexPattern.ToDotNet(@"(\w)['""](\s|$)"), RegexOptions.CultureInvariant);

    /// <summary>Line 1819: <c>re.sub(r'(\s|^)[\'"](\w)', r'\1 \2', ...)</c>, an opening quote.</summary>
    private static readonly Regex OpeningQuote = new(PythonRegexPattern.ToDotNet(@"(\s|^)['""](\w)"), RegexOptions.CultureInvariant);

    /// <summary>
    /// <c>parseDT(datetimeString, sourceTime)</c> with <c>tzinfo=None</c> (lines 1730-1777): <see cref="Parse"/>,
    /// then <c>datetime.datetime(*time_struct[:6])</c>, naive, as <c>localize</c>'s
    /// <c>dt.replace(tzinfo=None)</c> leaves it. A <c>datetime</c> source is passed as its
    /// <c>timetuple()</c>, which is what <paramref name="sourceTime"/> holds.
    /// </summary>
    /// <param name="datetimeString">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The <c>datetime</c> and the parse's context.</returns>
    /// <exception cref="Csv.PythonException">What <see cref="Parse"/> or <c>datetime</c> raises.</exception>
    public (DateTime Value, ParseDateTimeContext Context) ParseDT(string datetimeString, PythonStructTime? sourceTime = null)
    {
        (PythonStructTime t, ParseDateTimeContext context) = Parse(datetimeString, sourceTime);
        return (NewPythonDateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second), context);
    }

    /// <summary>
    /// <c>parse(datetimeString, sourceTime, VERSION_CONTEXT_STYLE)</c> (lines 1778-1869): drops a full stop
    /// after a word and spaces off quotes (lines 1817-1819), reads a missing source as
    /// <c>time.localtime()</c> (line 1830), then, in a new context, lowers and strips the text and hands
    /// it to the first <c>_partialParse*</c> that matches, in the order of lines 1838-1847, until none
    /// matches or nothing is left. <c>VERSION_FLAG_STYLE</c>'s flag is the context's
    /// <see cref="ParseDateTimeContext.DateTimeFlag"/>.
    /// </summary>
    /// <param name="datetimeString">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The <c>struct_time</c> and the parse's context.</returns>
    /// <exception cref="Csv.PythonException">What a <c>_partialParse*</c> raises.</exception>
    public (PythonStructTime Value, ParseDateTimeContext Context) Parse(string datetimeString, PythonStructTime? sourceTime = null)
    {
        datetimeString = WordFullStop.Replace(datetimeString, "${g1}${g2}");
        datetimeString = ClosingQuote.Replace(datetimeString, "${g1} ${g2}");
        datetimeString = OpeningQuote.Replace(datetimeString, "${g1} ${g2}");
        PythonStructTime? source = sourceTime ?? PythonStructTime.LocalTime(Ptc.TimeProvider);
        return RunInContext(context =>
        {
            string s = PythonStrings.Strip(PythonStrings.Lower(datetimeString));
            while (s.Length > 0)
            {
                (s, source) = ParseFirstMatch(s, source);
            }

            return (source ?? PythonStructTime.LocalTime(Ptc.TimeProvider), context);
        });
    }

    /// <summary>
    /// Lines 1838-1856: the first <c>_partialParse*</c> that matches gives the stripped text left and the
    /// source; when none matches, the text left is <c>''</c>.
    /// </summary>
    private (string Remaining, PythonStructTime? SourceTime) ParseFirstMatch(string s, PythonStructTime? sourceTime)
    {
        Func<string, PythonStructTime?, (string, PythonStructTime?, bool)>[] parseMethods =
        [
            PartialParseModifier,
            PartialParseUnits,
            PartialParseQUnits,
            PartialParseDateStr,
            PartialParseDateStd,
            PartialParseDayStr,
            PartialParseWeekday,
            PartialParseTimeStr,
            PartialParseMeridian,
            PartialParseTimeStd,
        ];
        foreach (Func<string, PythonStructTime?, (string, PythonStructTime?, bool)> parseMethod in parseMethods)
        {
            (string retS, PythonStructTime? retTime, bool matched) = parseMethod(s, sourceTime);
            if (matched)
            {
                return (PythonStrings.Strip(retS), retTime);
            }
        }

        return (string.Empty, sourceTime);
    }
}
