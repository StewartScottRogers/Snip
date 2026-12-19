using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTimeNlp;

/// <summary>
/// parsedatetime 2.6's <c>Calendar.nlp</c> (<c>__init__.py</c> lines 1939-2241): finds each date and
/// time fragment in natural language text, groups the fragments that stand next to one another, and
/// parses each group with <c>Calendar.parse</c>.
/// </summary>
/// <remarks>
/// <c>nlp</c>'s <c>version</c> argument is passed on to <c>parse</c>; <see cref="ParseDateTimeCalendar.Parse"/>
/// always returns the <c>pdtContext</c>, as <c>VERSION_CONTEXT_STYLE</c> (agate's) does, so it is left out.
/// Each <c>datetime.datetime(*parsed_datetime[:6])</c> of a <c>parse</c> is
/// <see cref="ParseDateTimeCalendar.ParseDT(string, PythonStructTime?)"/>, which builds exactly that.
/// </remarks>
public static class ParseDateTimeCalendarNlp
{
    /// <summary>Line 1968: <c>re.sub(r'(\w)(\.)(\s)', r'\1 \3', ...)</c>, a word's full stop before a space.</summary>
    private static readonly Regex WordFullStopSpace = PythonRegex(@"(\w)(\.)(\s)");

    /// <summary>Line 1969: <c>re.sub(r'(\w)(\'|")(\s|$)', r'\1 \3', ...)</c>, a closing quote.</summary>
    private static readonly Regex WordQuote = PythonRegex(@"(\w)('|"")(\s|$)");

    /// <summary>Line 1970: <c>re.sub(r'(\s|^)(\'|")(\w)', r'\1 \3', ...)</c>, an opening quote.</summary>
    private static readonly Regex QuoteWord = PythonRegex(@"(\s|^)('|"")(\w)");

    /// <summary>
    /// <c>nlp(inputString, sourceTime)</c>: each grouping of date and time text in
    /// <paramref name="inputString"/>, parsed from <paramref name="sourceTime"/>.
    /// </summary>
    /// <param name="calendar">The calendar, <c>self</c>.</param>
    /// <param name="inputString">The natural language text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>time.localtime()</c>.</param>
    /// <returns>
    /// The tuples, in order (empty when no grouping holds enough to parse), or <see langword="null"/>
    /// (None) for text with no match, or with one match that is only a modifier.
    /// </returns>
    /// <exception cref="PythonException">What <c>parse</c> and <c>datetime</c> raise.</exception>
    public static IReadOnlyList<ParseDateTimeNlpMatch>? Nlp(
        this ParseDateTimeCalendar calendar, string inputString, PythonStructTime? sourceTime = null)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        return Run(calendar, inputString, text => calendar.ParseDT(text, sourceTime));
    }

    /// <summary>
    /// <c>nlp(inputString, sourceTime)</c> with a <c>datetime</c> source, as agate's <c>Date.cast</c> and
    /// <c>DateTime.cast</c> pass <c>ZERO_DT</c>: <c>parse</c> reads its <c>timetuple()</c> (line 1821).
    /// </summary>
    /// <param name="calendar">The calendar, <c>self</c>.</param>
    /// <param name="inputString">The natural language text.</param>
    /// <param name="sourceTime">The base date and time.</param>
    /// <returns>The tuples, as <see cref="Nlp(ParseDateTimeCalendar, string, PythonStructTime?)"/> gives them.</returns>
    /// <exception cref="PythonException">What <c>parse</c> and <c>datetime</c> raise.</exception>
    public static IReadOnlyList<ParseDateTimeNlpMatch>? Nlp(
        this ParseDateTimeCalendar calendar, string inputString, DateTime sourceTime)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        return Run(calendar, inputString, text => calendar.ParseDT(text, sourceTime));
    }

    /// <summary>Lines 1962-2241, with <paramref name="parseDT"/> as <c>self.parse</c> and its <c>datetime</c>.</summary>
    private static List<ParseDateTimeNlpMatch>? Run(
        ParseDateTimeCalendar calendar,
        string inputString,
        Func<string, (DateTime Value, ParseDateTimeContext Context)> parseDT)
    {
        ArgumentNullException.ThrowIfNull(inputString);
        string origInputString = inputString;
        inputString = PythonStrings.Lower(WordFullStopSpace.Replace(inputString, "${g1} ${g3}"));
        inputString = WordQuote.Replace(inputString, "${g1} ${g3}");
        inputString = QuoteWord.Replace(inputString, "${g1} ${g3}");

        List<LeftmostMatch> matches = new NlpScan(calendar, inputString).FindMatches();
        Grouping grouping = new(matches, origInputString, inputString, parseDT);
        return matches.Count switch
        {
            0 => null,
            1 => grouping.SingleMatch(),
            _ => grouping.InProximity(),
        };
    }

    /// <summary>Python's <c>s[start:end]</c> on non-negative indices: both are clamped to the text.</summary>
    private static string Slice(string s, int start, int end)
    {
        start = Math.Min(start, s.Length);
        end = Math.Clamp(end, start, s.Length);
        return s[start..end];
    }

    /// <summary>A CPython <c>re</c> pattern on <c>str</c>, translated by <see cref="PythonRegexPattern"/>.</summary>
    private static Regex PythonRegex(string pattern) =>
        new(PythonRegexPattern.ToDotNet(pattern), RegexOptions.CultureInvariant);

    /// <summary>
    /// <c>leftmost_match</c>, the list <c>[startpos, endpos, matchedstring, flags, type]</c>: flags 0 is
    /// a modifier, 1 a date, 2 a time and 3 units.
    /// </summary>
    private sealed class LeftmostMatch
    {
        /// <summary>Gets or sets <c>leftmost_match[0]</c>, the start.</summary>
        public int Start { get; set; }

        /// <summary>Gets or sets <c>leftmost_match[1]</c>, the end; 0 while nothing has matched.</summary>
        public int End { get; set; }

        /// <summary>Gets or sets <c>leftmost_match[2]</c>, the matched text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets <c>leftmost_match[3]</c>, the flags.</summary>
        public int Flags { get; set; }

        /// <summary>
        /// The test each search makes, <c>if leftmost_match[1] == 0 or leftmost_match[0] &gt; start</c>,
        /// and the assignment it guards. (<c>leftmost_match[4]</c>, the type, is only logged.)
        /// </summary>
        /// <returns>Whether the match was taken as the leftmost.</returns>
        public bool Offer(int start, int end, string text, int flags)
        {
            if (End != 0 && Start <= start)
            {
                return false;
            }

            (Start, End, Text, Flags) = (start, end, text, flags);
            return true;
        }
    }

    /// <summary>Lines 1972-2163: the <c>while startpos &lt; len(inputString)</c> loop.</summary>
    private sealed class NlpScan(ParseDateTimeCalendar calendar, string inputString)
    {
        private readonly List<LeftmostMatch> matches = [];
        private int startpos;
        private string rest = string.Empty;
        private LeftmostMatch leftmost = new();

        /// <summary>Runs the loop.</summary>
        /// <returns><c>matches</c>, each fragment found, in order.</returns>
        public List<LeftmostMatch> FindMatches()
        {
            while (startpos < inputString.Length)
            {
                FindLeftmost();

                // Lines 2148-2163: continue after the match, or stop when nothing matched.
                startpos = leftmost.End;
                if (startpos == 0)
                {
                    startpos = inputString.Length;
                }
                else
                {
                    ApplyNlpPrefix();
                    matches.Add(leftmost);
                }
            }

            return matches;
        }

        /// <summary>Lines 1977-2146: every search on <c>inputString[startpos:]</c>, keeping the leftmost.</summary>
        private void FindLeftmost()
        {
            leftmost = new LeftmostMatch();
            rest = inputString[startpos..];
            OfferWhole("CRE_MODIFIER", 0);
            OfferUnits("CRE_UNITS", "units");
            OfferUnits("CRE_QUNITS", "qunits");
            OfferDate("CRE_DATE3");
            OfferDate("CRE_DATE");
            OfferWhole("CRE_DAY", 1);
            OfferWeekday();
            OfferWhole("CRE_TIME", 2);
            OfferMeridian();
            OfferTimeStd();
            OfferUnitsOnly();
        }

        /// <summary>
        /// Lines 1983-1992 (<c>CRE_MODIFIER</c>, flags 0), 2068-2077 (<c>CRE_DAY</c>, 1) and 2091-2100
        /// (<c>CRE_TIME</c>, 2): the whole match.
        /// </summary>
        private void OfferWhole(string name, int flags)
        {
            Match m = calendar.Ptc.Compiled(name).Match(rest);
            if (m.Success)
            {
                OfferGroup(m, flags);
            }
        }

        /// <summary>
        /// Lines 1994-2033: the <c>qty</c> of a <c>CRE_UNITS</c> or <c>CRE_QUNITS</c> match that
        /// <c>_UnitsTrapped</c> does not take for a day suffix, with a <c>-</c> before it. As in the
        /// source, the <c>-</c> is looked for at the quantity's offset in <c>inputString[startpos:]</c>
        /// minus one, but in <c>inputString</c> itself.
        /// </summary>
        private void OfferUnits(string name, string key)
        {
            Match m = calendar.Ptc.Compiled(name).Match(rest);
            if (!m.Success || calendar.UnitsTrapped(rest, m, key))
            {
                return;
            }

            Group qty = m.Groups["qty"];
            if (OfferGroup(qty, 3) && qty.Index > 0 && inputString[qty.Index - 1] == '-')
            {
                leftmost.Start--;
                leftmost.Text = "-" + leftmost.Text;
            }
        }

        /// <summary>Lines 2035-2066: the <c>date</c> group of <c>CRE_DATE3</c> and of <c>CRE_DATE</c>, flags 1.</summary>
        private void OfferDate(string name)
        {
            Match m = calendar.Ptc.Compiled(name).Match(rest);
            if (m.Success)
            {
                OfferGroup(m.Groups["date"], 1);
            }
        }

        /// <summary>
        /// Lines 2079-2089: a <c>CRE_WEEKDAY</c> match, flags 1, unless the whole of
        /// <c>inputString[startpos:]</c> is a <c>dayOffsets</c> key.
        /// </summary>
        private void OfferWeekday()
        {
            Match m = calendar.Ptc.Compiled("CRE_WEEKDAY").Match(rest);
            if (m.Success && !calendar.Ptc.Locale.DayOffsets.ContainsKey(rest))
            {
                OfferGroup(m, 1);
            }
        }

        /// <summary>Lines 2102-2112: <c>CRE_TIMEHMS2</c> from <c>hours</c> to the end of <c>meridian</c>, flags 2.</summary>
        private void OfferMeridian()
        {
            Match m = calendar.Ptc.Compiled("CRE_TIMEHMS2").Match(rest);
            if (m.Success)
            {
                Group meridian = m.Groups["meridian"];
                OfferSpan(m.Groups["hours"].Index, meridian.Index + meridian.Length, 2);
            }
        }

        /// <summary>
        /// Lines 2114-2127: <c>CRE_TIMEHMS</c> from <c>hours</c> to the end of <c>seconds</c>, or of
        /// <c>minutes</c> when there are no seconds, flags 2.
        /// </summary>
        private void OfferTimeStd()
        {
            Match m = calendar.Ptc.Compiled("CRE_TIMEHMS").Match(rest);
            if (m.Success)
            {
                Group last = m.Groups["seconds"].Success ? m.Groups["seconds"] : m.Groups["minutes"];
                OfferSpan(m.Groups["hours"].Index, last.Index + last.Length, 2);
            }
        }

        /// <summary>
        /// Lines 2129-2146: after a modifier, a <c>CRE_UNITS_ONLY</c> match with only white space
        /// before it, flags 3, so that <c>next month</c> parses and <c>Next is the word 'month'</c> does not.
        /// </summary>
        private void OfferUnitsOnly()
        {
            if (matches.Count == 0 || matches[^1].Flags != 0)
            {
                return;
            }

            Match m = calendar.Ptc.Compiled("CRE_UNITS_ONLY").Match(rest);
            if (m.Success && PythonStrings.Strip(rest[..m.Index]).Length == 0)
            {
                OfferGroup(m, 3);
            }
        }

        /// <summary>
        /// Lines 2155-2161: a date, time or units match takes in an <c>on</c>, <c>at</c> or <c>in</c>
        /// before it, found by <c>CRE_NLP_PREFIX</c> in the text before it followed by a space and its flags.
        /// </summary>
        private void ApplyNlpPrefix()
        {
            if (leftmost.Flags == 0)
            {
                return;
            }

            string prefixed = inputString[..leftmost.Start] + " " + leftmost.Flags.ToString(CultureInfo.InvariantCulture);
            Match m = calendar.Ptc.Compiled("CRE_NLP_PREFIX").Match(prefixed);
            if (m.Success)
            {
                leftmost.Start = m.Groups["nlp_prefix"].Index;
                leftmost.Text = Slice(inputString, leftmost.Start, leftmost.End);
            }
        }

        /// <summary>Offers a group of a match on <c>inputString[startpos:]</c>, at its place in <c>inputString</c>.</summary>
        private bool OfferGroup(Group group, int flags) =>
            leftmost.Offer(group.Index + startpos, group.Index + group.Length + startpos, group.Value, flags);

        /// <summary>Offers <c>inputString[start:end]</c> of offsets in <c>inputString[startpos:]</c>.</summary>
        private void OfferSpan(int start, int end, int flags) =>
            leftmost.Offer(start + startpos, end + startpos, inputString[(start + startpos)..(end + startpos)], flags);
    }

    /// <summary>Lines 2164-2241: the matches grouped by proximity, each group parsed.</summary>
    private sealed class Grouping(
        List<LeftmostMatch> matches,
        string origInputString,
        string inputString,
        Func<string, (DateTime Value, ParseDateTimeContext Context)> parseDT)
    {
        /// <summary>
        /// Lines 2228-2239: one match is None when it is only a modifier, otherwise <c>parse</c> of its
        /// lowered text, with the original text as the matched text.
        /// </summary>
        /// <returns>The one tuple, or <see langword="null"/>.</returns>
        public List<ParseDateTimeNlpMatch>? SingleMatch()
        {
            LeftmostMatch match = matches[0];
            if (match.Flags == 0)
            {
                return null;
            }

            string combined = Slice(origInputString, match.Start, match.End);
            return [NewMatch(parseDT(match.Text), match.Start, match.End, combined)];
        }

        /// <summary>
        /// Lines 2167-2223: runs of matches with nothing but white space between them in the original
        /// text are one group; a group holding a date, time or units match (flags 1, 2 or 3, the
        /// source's <c>date or time or units</c>) is parsed from the original text it spans.
        /// </summary>
        /// <returns>The tuples, possibly none.</returns>
        public List<ParseDateTimeNlpMatch> InProximity()
        {
            List<ParseDateTimeNlpMatch> proximityMatches = [];
            int fromMatchIndex = 0;
            bool enough = matches[0].Flags != 0;
            for (int i = 1; i < matches.Count; i++)
            {
                string between = Slice(origInputString, matches[i - 1].End, matches[i].Start);
                if (PythonStrings.Strip(PythonStrings.Lower(between)).Length != 0)
                {
                    AddGroup(proximityMatches, enough, fromMatchIndex, i - 1);
                    fromMatchIndex = i;
                    enough = false;
                }

                enough |= matches[i].Flags != 0;
            }

            AddGroup(proximityMatches, enough, fromMatchIndex, matches.Count - 1);
            return proximityMatches;
        }

        /// <summary>Lines 2185-2196 and 2213-2223: parses the group from one match to another when it holds enough.</summary>
        private void AddGroup(List<ParseDateTimeNlpMatch> proximityMatches, bool enough, int from, int to)
        {
            if (!enough)
            {
                return;
            }

            string combined = Slice(origInputString, matches[from].Start, matches[to].End);
            proximityMatches.Add(NewMatch(parseDT(combined), matches[from].Start, matches[to].End, combined));
        }

        /// <summary>One tuple, its positions counted in code points of <c>inputString</c>, as CPython counts.</summary>
        private ParseDateTimeNlpMatch NewMatch(
            (DateTime Value, ParseDateTimeContext Context) parsed, int start, int end, string combined) =>
            new(parsed.Value, parsed.Context, CodePointIndex(start), CodePointIndex(end), combined);

        /// <summary>The code point index of a UTF-16 index into <c>inputString</c>.</summary>
        private int CodePointIndex(int index) => CodePoints.Of(Slice(inputString, 0, index)).Count;
    }
}
