using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>
/// parsedatetime 2.6's <c>Calendar.parseDT</c> (<c>__init__.py</c> lines 1730-1777) and
/// <c>Calendar.parse</c> (lines 1778-1869).
/// </summary>
public sealed partial class ParseDateTimeCalendar
{
    /// <summary><c>parse</c> line 1814: <c>re.sub(r'(\w)\.(\s)', r'\1\2', ...)</c>, a word's trailing full stop.</summary>
    private static readonly Regex WordThenFullStop = PythonRegex(@"(\w)\.(\s)");

    /// <summary><c>parse</c> line 1815: <c>re.sub(r'(\w)[\'"](\s|$)', r'\1 \2', ...)</c>, a closing quote.</summary>
    private static readonly Regex WordThenQuote = PythonRegex(@"(\w)['""](\s|$)");

    /// <summary><c>parse</c> line 1816: <c>re.sub(r'(\s|^)[\'"](\w)', r'\1 \2', ...)</c>, an opening quote.</summary>
    private static readonly Regex QuoteThenWord = PythonRegex(@"(\s|^)['""](\w)");

    /// <summary>
    /// <c>parse(datetimeString, sourceTime)</c>: drops a full stop after a word and spaces off quotes
    /// (lines 1814-1816), reads a missing <paramref name="sourceTime"/> as <c>time.localtime()</c>, then,
    /// in a new context, takes the lowered and stripped text through the first of
    /// <c>_partialParseModifier</c>, <c>_partialParseUnits</c>, <c>_partialParseQUnits</c>,
    /// <c>_partialParseDateStr</c>, <c>_partialParseDateStd</c>, <c>_partialParseDayStr</c>,
    /// <c>_partialParseWeekday</c>, <c>_partialParseTimeStr</c>, <c>_partialParseMeridian</c> and
    /// <c>_partialParseTimeStd</c> that matches, again on what it leaves, until none matches or no text
    /// is left. A source time a partial parse leaves as None becomes <c>time.localtime()</c>.
    /// </summary>
    /// <remarks>
    /// The context is returned whatever <see cref="Version"/> is, as <c>VERSION_CONTEXT_STYLE</c> returns
    /// it; <c>VERSION_FLAG_STYLE</c>'s flag is its <see cref="ParseDateTimeContext.DateTimeFlag"/>. A
    /// <c>datetime</c> source is passed through <see cref="ParseDT(string, DateTime)"/>, which reads its
    /// <c>timetuple()</c> as line 1821 does; line 1825's <c>ValueError</c> for any other type cannot arise.
    /// </remarks>
    /// <param name="datetimeString">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for the local now.</param>
    /// <returns>The time parsed (the source time where nothing parsed) and the context of the parse.</returns>
    /// <exception cref="Csv.PythonException">What the partial parses raise.</exception>
    public (PythonStructTime Value, ParseDateTimeContext Context) Parse(string datetimeString, PythonStructTime? sourceTime)
    {
        ArgumentNullException.ThrowIfNull(datetimeString);
        datetimeString = WordThenFullStop.Replace(datetimeString, "${g1}${g2}");
        datetimeString = WordThenQuote.Replace(datetimeString, "${g1} ${g2}");
        datetimeString = QuoteThenWord.Replace(datetimeString, "${g1} ${g2}");
        PythonStructTime? source = sourceTime ?? PythonStructTime.LocalTime(Ptc.TimeProvider);
        return RunInContext(context =>
        {
            string s = PythonStrings.Strip(PythonStrings.Lower(datetimeString));
            while (s.Length > 0)
            {
                (s, source) = ParseFirstMatch(s, source);
            }

            // Lines 1857-1859: a source left as None is time.localtime().
            return (source.GetValueOrDefault(PythonStructTime.LocalTime(Ptc.TimeProvider)), context);
        });
    }

    /// <summary>
    /// <c>parseDT(datetimeString, sourceTime, tzinfo=None)</c>: <see cref="Parse"/>'s time as a naive
    /// <c>datetime.datetime(*time_struct[:6])</c>, with the context of the parse.
    /// </summary>
    /// <param name="datetimeString">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for the local now.</param>
    /// <returns>The date and time parsed and the context of the parse.</returns>
    /// <exception cref="Csv.PythonException">
    /// What <see cref="Parse"/> raises, and <c>ValueError</c> for a time <c>datetime</c> rejects.
    /// </exception>
    public (DateTime Value, ParseDateTimeContext Context) ParseDT(string datetimeString, PythonStructTime? sourceTime = null)
    {
        (PythonStructTime t, ParseDateTimeContext context) = Parse(datetimeString, sourceTime);
        return (NewPythonDateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second), context);
    }

    /// <summary>
    /// <c>parseDT</c> with a <c>datetime</c> source (line 1756): its <c>timetuple()</c>, with
    /// <c>tm_isdst</c> -1, is the source time, as agate passes <c>ZERO_DT</c>.
    /// </summary>
    /// <param name="datetimeString">The date and time text.</param>
    /// <param name="sourceTime">The base date and time.</param>
    /// <returns>The date and time parsed and the context of the parse.</returns>
    /// <exception cref="Csv.PythonException">What <see cref="ParseDT(string, PythonStructTime?)"/> raises.</exception>
    public (DateTime Value, ParseDateTimeContext Context) ParseDT(string datetimeString, DateTime sourceTime) =>
        ParseDT(datetimeString, TimeTuple(sourceTime));

    /// <summary>
    /// Lines 1834-1850: the first partial parse that matches gives the stripped text it leaves and its
    /// source time; when none matches, no text is left.
    /// </summary>
    private (string Remaining, PythonStructTime? SourceTime) ParseFirstMatch(string s, PythonStructTime? sourceTime)
    {
        Func<string, PythonStructTime?, (string, PythonStructTime?, bool)>[] parseMethods =
        [
            PartialParseModifier, PartialParseUnits, PartialParseQUnits, PartialParseDateStr, PartialParseDateStd,
            PartialParseDayStr, PartialParseWeekday, PartialParseTimeStr, PartialParseMeridian, PartialParseTimeStd,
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

    /// <summary>A CPython <c>re</c> pattern on <c>str</c>, translated by <see cref="PythonRegexPattern"/>.</summary>
    private static Regex PythonRegex(string pattern) =>
        new(PythonRegexPattern.ToDotNet(pattern), RegexOptions.CultureInvariant);
}
