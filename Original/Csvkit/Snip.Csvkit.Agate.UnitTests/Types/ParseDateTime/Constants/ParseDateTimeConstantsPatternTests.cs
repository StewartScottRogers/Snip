using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

/// <summary>
/// Pins what each of parsedatetime 2.6's compiled <c>Constants</c> patterns finds (<c>re.search</c>) in a
/// sample, with <c>re.IGNORECASE | re.VERBOSE</c>; each row cites the <c>__init__.py</c> line that builds it.
/// </summary>
[TestClass]
public sealed class ParseDateTimeConstantsPatternTests
{
    private static readonly ParseDateTimeConstants Constants = new();

    /// <summary>The whole match and, where named, one group of each pattern on its sample.</summary>
    /// <param name="name">The <c>cre_source</c> name.</param>
    /// <param name="sample">The text searched.</param>
    /// <param name="expected">The whole match, <c>m.group()</c>.</param>
    /// <param name="group">A group to check, by name or Python number, or empty.</param>
    /// <param name="groupValue">That group's value.</param>
    [TestMethod]
    [DataRow("CRE_SPECIAL", "on monday", "on ", "special", "on")] // line 2542
    [DataRow("CRE_NUMBER", "3.5 days", "3.5", "", "")] // line 2539
    [DataRow("CRE_NUMBER", "twenty five", "twenty", "", "")] // line 2539
    [DataRow("CRE_UNITS", "in 5 minutes", "5 minutes", "units", "minutes")] // line 2548
    [DataRow("CRE_UNITS_ONLY", "3 Weeks", "Weeks", "1", "Weeks")] // line 2545
    [DataRow("CRE_QUNITS", "5h", "5h", "qunits", "h")] // line 2554
    [DataRow("CRE_MODIFIER", "next week", "next", "", "")] // line 2560
    [DataRow("CRE_MODIFIER", "the end of May", "end of", "", "")] // line 2560: re.escape('end of') is 'end\ of'
    [DataRow("CRE_TIMEHMS", "at 10:30:45", " 10:30:45", "5", "45")] // line 2564
    [DataRow("CRE_TIMEHMS2", "5pm", "5pm", "meridian", "pm")] // lines 2574 and 2599
    [DataRow("CRE_TIMEHMS2", "5:30 a.m.", "5:30 a", "meridian", "a")] // line 2599: \b after the final "." fails, so the alternation falls to "a"
    [DataRow("CRE_DATE", "on 12/25/2024", " 12/25/2024", "date", "12/25/2024")] // line 2608
    [DataRow("CRE_DATE", "2024-12-25", "2024-12-25", "date", "2024-12-25")] // line 2608
    [DataRow("CRE_DATE2", "2024-12-25", "-", "", "")] // line 2616
    [DataRow("CRE_DATE3", "August 25, 2024", "August 25, 2024", "year", "2024")] // line 2499
    [DataRow("CRE_DATE3", "August 25, 2024", "August 25, 2024", "day", "25")] // line 2499
    [DataRow("CRE_DATE3", "25 at 10:30", "", "", "")] // line 2499: (?(mthname)|$-^) fails without a month name
    [DataRow("CRE_DATE4", "25th August 2024", "25th August 2024", "suffix", "th")] // line 2475
    [DataRow("CRE_MONTH", "in March 2024", " March 2024", "month", "March 2024")] // line 2520
    [DataRow("CRE_WEEKDAY", "next tues", "tues", "", "")] // line 2533
    [DataRow("CRE_DAY", "see you Tomorrow", "Tomorrow", "", "")] // line 2620
    [DataRow("CRE_DAY2", "25th", "25th", "suffix", "th")] // line 2626
    [DataRow("CRE_TIME", "at noon", "noon", "", "")] // line 2630
    [DataRow("CRE_REMAINING", "a  b", "  ", "", "")] // line 2636
    [DataRow("CRE_RTIMEHMS", "10:30:45", "10:30:45", "5", "45")] // line 2639
    [DataRow("CRE_RTIMEHMS2", "5:30pm", "5:30pm", "7", "pm")] // lines 2645 and 2652
    [DataRow("CRE_RDATE", "12/25/2024", "12/25/2024", "2", "/2024")] // line 2655
    [DataRow("CRE_RDATE3", "August 25, 2024", "August 25, 2024", "8", ", 2024")] // line 2656
    [DataRow("CRE_DATERNG1", "1/1/2024 - 2/1/2024", "1/1/2024 - 2/1/2024", "", "")] // line 2670
    [DataRow("CRE_DATERNG2", "August 25 - September 3", "August 25 - September 3", "", "")] // line 2674
    [DataRow("CRE_DATERNG3", "August 25 - 27th", "August 25 - 27th", "", "")] // line 2678
    [DataRow("CRE_TIMERNG1", "5pm - 7pm", "5pm - 7pm", "", "")] // line 2682
    [DataRow("CRE_TIMERNG2", "10:00 - 11:30", "10:00 - 11:30", "", "")] // line 2685
    [DataRow("CRE_TIMERNG3", "5 - 7pm", "5 - 7pm", "", "")] // line 2689
    [DataRow("CRE_TIMERNG4", "10:00 - 11pm", "10:00 - 11pm", "", "")] // line 2693
    [DataRow("CRE_NLP_PREFIX", "at 2", "at 2", "nlp_prefix", "at 2")] // line 2587
    public void Pattern_Sample_FindsPythonsMatch(string name, string sample, string expected, string group, string groupValue)
    {
        Match match = Constants.Compiled(name).Match(sample);

        Assert.AreEqual(expected, match.Success ? match.Value : string.Empty);
        if (group.Length > 0)
        {
            Group found = int.TryParse(group, out int number) ? match.Groups[number] : match.Groups[group];
            Assert.AreEqual(groupValue, found.Value);
        }
    }
}
