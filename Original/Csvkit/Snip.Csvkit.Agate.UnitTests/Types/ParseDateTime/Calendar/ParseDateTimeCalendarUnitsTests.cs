using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>
/// Pins parsedatetime 2.6's quantities and units (<c>__init__.py</c>): <c>_convertUnitAsWords</c>,
/// <c>_buildTime</c>, <c>_quantityToReal</c>, <c>_evalUnits</c>, <c>_evalQUnits</c>,
/// <c>_UnitsTrapped</c> and the unit partial parses. Every expected value is read from the cited lines.
/// The source time is Monday 15 July 2024 10:20:30; the clock's <c>time.localtime()</c> is Monday
/// 1 July 2024 12:00:00 in daylight saving time.
/// </summary>
[TestClass]
public sealed class ParseDateTimeCalendarUnitsTests
{
    private static readonly PythonStructTime Source = new(2024, 7, 15, 10, 20, 30, 0, 197, 0);

    /// <summary><c>_convertUnitAsWords</c> lines 306-322: small words add, <c>hundred</c> multiplies, a magnitude closes a group, <c>and</c> is skipped.</summary>
    [TestMethod]
    [DataRow("two hundred and five", 205)]
    [DataRow("three thousand, twenty-one", 3021)]
    [DataRow("twelve", 12)]
    public void ConvertUnitAsWords_NumberWords_ReturnsTheirValue(string text, int expected)
    {
        Assert.AreEqual(new BigInteger(expected), NewCalendar().ConvertUnitAsWords(text));
    }

    /// <summary><c>_convertUnitAsWords</c> line 321: any other word raises <c>Exception('Unknown number: ' + word)</c>.</summary>
    [TestMethod]
    [DataRow("two bogus", "Unknown number: bogus")]
    [DataRow("", "Unknown number: ")]
    public void ConvertUnitAsWords_UnknownWord_RaisesException(string text, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => NewCalendar().ConvertUnitAsWords(text));

        Assert.AreEqual("Exception", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    /// <summary>
    /// <c>_quantityToReal</c> lines 746-760: empty is 1.0, a float with a comma read as a point, a
    /// <c>numbers</c> word (which lacks <c>twelve</c>), else 0.0.
    /// </summary>
    [TestMethod]
    [DataRow("", 1.0)]
    [DataRow("2", 2.0)]
    [DataRow("1,5", 1.5)]
    [DataRow("two", 2.0)]
    [DataRow("twelve", 0.0)]
    [DataRow("bogus", 0.0)]
    public void QuantityToReal_Quantity_ReturnsItsFloat(string quantity, double expected)
    {
        Assert.AreEqual(expected, NewCalendar().QuantityToReal(quantity));
    }

    /// <summary>
    /// <c>_buildTime</c> lines 366-391: the unit's spelling mapped to its <c>units</c> key, years and
    /// months moved by <c>inc</c>, days to weeks by a <c>timedelta</c>, and the key's accuracy added.
    /// </summary>
    [TestMethod]
    [DataRow(" 2 ", "years", 2026, 7, 15, 10, 20, 30, 2, 196, ParseDateTimeContext.AccuracyYear)]
    [DataRow("1", "mth", 2024, 8, 15, 10, 20, 30, 3, 228, ParseDateTimeContext.AccuracyMonth)]
    [DataRow("1.5", "d", 2024, 7, 16, 22, 20, 30, 1, 198, ParseDateTimeContext.AccuracyDay)]
    [DataRow("2", "w", 2024, 7, 29, 10, 20, 30, 0, 211, ParseDateTimeContext.AccuracyWeek)]
    [DataRow("-3", "hr", 2024, 7, 15, 7, 20, 30, 0, 197, ParseDateTimeContext.AccuracyHour)]
    [DataRow("5", "min", 2024, 7, 15, 10, 25, 30, 0, 197, ParseDateTimeContext.AccuracyMinute)]
    [DataRow("30", "s", 2024, 7, 15, 10, 21, 0, 0, 197, ParseDateTimeContext.AccuracySecond)]
    public void BuildTime_QuantityOfUnits_MovesTheSource(
        string quantity, string units, int year, int month, int day, int hour, int minute, int second, int weekDay, int yearDay, int accuracy)
    {
        (PythonStructTime time, int contextAccuracy) = Evaluate(calendar => calendar.BuildTime(Source, quantity, string.Empty, units));

        Assert.AreEqual(new PythonStructTime(year, month, day, hour, minute, second, weekDay, yearDay, -1), time);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary><c>_buildTime</c> lines 356-360: a modifier multiplies the quantity (None read as 1.0) and missing units become <c>dy</c>.</summary>
    [TestMethod]
    public void BuildTime_Modifier_MultipliesTheQuantityInDays()
    {
        (PythonStructTime time, int accuracy) = Evaluate(calendar => calendar.BuildTime(Source, null, "ago", null));

        Assert.AreEqual(new PythonStructTime(2024, 7, 14, 10, 20, 30, 6, 196, -1), time);
        Assert.AreEqual(ParseDateTimeContext.AccuracyDay, accuracy);
    }

    /// <summary><c>_buildTime</c> lines 356-360: a modifier keeps units that are given.</summary>
    [TestMethod]
    public void BuildTime_ModifierWithUnits_KeepsTheUnits()
    {
        (PythonStructTime time, int accuracy) = Evaluate(calendar => calendar.BuildTime(Source, "2", "ago", "hours"));

        Assert.AreEqual(new PythonStructTime(2024, 7, 15, 8, 20, 30, 0, 197, -1), time);
        Assert.AreEqual(ParseDateTimeContext.AccuracyHour, accuracy);
    }

    /// <summary><c>_buildTime</c> line 348: a missing source is <c>time.localtime()</c>.</summary>
    [TestMethod]
    public void BuildTime_NoSource_StartsFromLocalTime()
    {
        (PythonStructTime time, _) = Evaluate(calendar => calendar.BuildTime(null, "1", null, "hours"));

        Assert.AreEqual(new PythonStructTime(2024, 7, 1, 13, 0, 0, 0, 183, -1), time);
    }

    /// <summary>
    /// <c>_buildTime</c> lines 380-387: an <c>OverflowError</c> (a year past 9999, a <c>timedelta</c>
    /// past its limit or an infinity, a date past the calendar) leaves the source and adds no accuracy.
    /// </summary>
    [TestMethod]
    [DataRow("9999", "years")]
    [DataRow("1e20", "days")]
    [DataRow("inf", "seconds")]
    [DataRow("3000000", "days")]
    public void BuildTime_Overflow_ReturnsTheSourceWithoutAccuracy(string quantity, string units)
    {
        (PythonStructTime time, int accuracy) = Evaluate(calendar => calendar.BuildTime(Source, quantity, string.Empty, units));

        Assert.AreEqual(Source with { IsDst = -1 }, time);
        Assert.AreEqual(0, accuracy);
    }

    /// <summary>
    /// <c>_buildTime</c> lines 380-391: a NaN quantity raises <c>timedelta</c>'s <c>ValueError</c>; a unit
    /// no accuracy name matches raises <c>KeyError</c>, None as <c>KeyError: None</c>.
    /// </summary>
    [TestMethod]
    [DataRow("nan", "days", "ValueError", "cannot convert float NaN to integer")]
    [DataRow("2", "fortnight", "KeyError", "'fortnight'")]
    [DataRow("2", null, "KeyError", "None")]
    public void BuildTime_BadQuantityOrUnit_Raises(string quantity, string? units, string typeName, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(
            () => Evaluate(calendar => calendar.BuildTime(Source, quantity, string.Empty, units)));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    /// <summary>
    /// <c>_partialParseUnits</c> lines 1337-1361 and <c>_evalUnits</c> lines 1071-1082: <c>in 2 weeks</c>
    /// takes the quantity and leaves <c>'in '</c>; <c>5 minutes</c> is the whole text and leaves
    /// <c>''</c>; a <c>-</c> before the quantity (lines 1349-1351) moves onto it, so <c>-3.0 days</c>
    /// (what <c>3 days ago</c>'s modifier builds) goes back three days.
    /// </summary>
    [TestMethod]
    [DataRow("in 2 weeks", "in ", 2024, 7, 29, 10, 20, 30, 0, 211, ParseDateTimeContext.AccuracyWeek)]
    [DataRow("5 minutes", "", 2024, 7, 15, 10, 25, 30, 0, 197, ParseDateTimeContext.AccuracyMinute)]
    [DataRow("-3.0 days", " ", 2024, 7, 12, 10, 20, 30, 4, 194, ParseDateTimeContext.AccuracyDay)]
    [DataRow("3 days ago", " ago", 2024, 7, 18, 10, 20, 30, 3, 200, ParseDateTimeContext.AccuracyDay)]
    public void PartialParseUnits_Units_EvaluatesThemAndLeavesTheRest(
        string text, string remaining, int year, int month, int day, int hour, int minute, int second, int weekDay, int yearDay, int accuracy)
    {
        ((string, PythonStructTime?, bool) result, int contextAccuracy) = Evaluate(calendar => calendar.PartialParseUnits(text, Source));

        Assert.AreEqual((remaining, (PythonStructTime?)new PythonStructTime(year, month, day, hour, minute, second, weekDay, yearDay, -1), true), result);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary><c>_partialParseQUnits</c> lines 1383-1408 and <c>_evalQUnits</c> lines 1089-1100: <c>5h</c> moves five hours.</summary>
    [TestMethod]
    public void PartialParseQUnits_QuantityAndLetter_EvaluatesThem()
    {
        ((string, PythonStructTime?, bool) result, int accuracy) = Evaluate(calendar => calendar.PartialParseQUnits("5h", Source));

        Assert.AreEqual((string.Empty, (PythonStructTime?)new PythonStructTime(2024, 7, 15, 15, 20, 30, 0, 197, -1), true), result);
        Assert.AreEqual(ParseDateTimeContext.AccuracyHour, accuracy);
    }

    /// <summary><c>_partialParseUnits</c> and <c>_partialParseQUnits</c> line 1411: text without units is returned as it was.</summary>
    [TestMethod]
    public void PartialParseUnits_NoUnits_ReturnsTheTextUnmatched()
    {
        ((string, PythonStructTime?, bool) units, _) = Evaluate(calendar => calendar.PartialParseUnits("soon", Source));
        ((string, PythonStructTime?, bool) qunits, _) = Evaluate(calendar => calendar.PartialParseQUnits("soon", null));

        Assert.AreEqual(("soon", (PythonStructTime?)Source, false), units);
        Assert.AreEqual(("soon", (PythonStructTime?)null, false), qunits);
    }

    /// <summary>
    /// <c>_UnitsTrapped</c> lines 1271-1282: a units match whose units start at <c>CRE_DAY2</c>'s suffix
    /// and whose quantity is the day and units is a trapped day suffix; anything else is not.
    /// </summary>
    [TestMethod]
    [DataRow("1st", @"(?<qty>1(?<units>st))", true)]
    [DataRow("1 st", @"(?<qty>1 (?<units>st))", false)]
    [DataRow("21st", @"2(?<qty>1(?<units>st))", false)]
    [DataRow("1sec", @"(?<qty>1(?<units>sec))", false)]
    [DataRow("1st", @"(?<qty>1(?<units>s)t)", false)]
    [DataRow("st", @"(?<qty>(?<units>st))", false)]
    public void UnitsTrapped_DaySuffix_IsTrapped(string text, string pattern, bool expected)
    {
        Match m = Regex.Match(text, pattern);

        Assert.AreEqual(expected, NewCalendar().UnitsTrapped(text, m, "units"));
    }

    /// <summary><c>_partialParseUnits</c> lines 1339-1341: a trapped match is not taken.</summary>
    [TestMethod]
    public void PartialParseUnits_TrappedDaySuffix_ReturnsTheTextUnmatched()
    {
        ParseDateTimeCalendar calendar = NewCalendar();
        calendar.Ptc.CreSource["CRE_UNITS"] = @"(?P<qty>\d+(?P<units>st))";

        (string, PythonStructTime?, bool) result = calendar.RunInContext(_ => calendar.PartialParseUnits("1st", Source));

        Assert.AreEqual(("1st", (PythonStructTime?)Source, false), result);
    }

    /// <summary><c>_evalUnits</c> lines 1077-1081: text without units leaves <c>units</c> unbound.</summary>
    [TestMethod]
    public void EvalUnits_NoUnits_RaisesUnboundLocalError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Evaluate(calendar => calendar.EvalUnits("soon", Source)));

        Assert.AreEqual("UnboundLocalError", error.TypeName);
        Assert.AreEqual("cannot access local variable 'units' where it is not associated with a value", error.Message);
    }

    private static ParseDateTimeCalendar NewCalendar() =>
        new(new ParseDateTimeConstants(new PythonStructTimeTests.FixedTimeProvider(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero))),
            ParseDateTimeCalendar.VersionContextStyle);

    private static (T Result, int Accuracy) Evaluate<T>(Func<ParseDateTimeCalendar, T> parse)
    {
        ParseDateTimeCalendar calendar = NewCalendar();
        return calendar.RunInContext(context => (parse(calendar), context.Accuracy));
    }
}
