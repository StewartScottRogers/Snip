using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>Pins parsedatetime 2.6's <c>Calendar._evalDT</c> (<c>__init__.py</c> lines 1016-1066): the struct time and the context it leaves.</summary>
[TestClass]
public sealed class ParseDateTimeCalendarEvalDTTests
{
    private const int DateAccuracy = ParseDateTimeContext.AccuracyYear | ParseDateTimeContext.AccuracyMonth | ParseDateTimeContext.AccuracyDay;
    private const int TimeAccuracy = ParseDateTimeContext.AccuracyHour | ParseDateTimeContext.AccuracyMinute | ParseDateTimeContext.AccuracySecond;

    /// <summary>Lines 1039-1050: an RFC 822 date gives year, month and day accuracy, and the clock's when hour, minute and second are all non-zero.</summary>
    [TestMethod]
    [DataRow("  Mon, 15 Jan 2024 10:20:30 +0100 ", 2024, 1, 15, 10, 20, 30, DateAccuracy | TimeAccuracy)]
    [DataRow("15 Jan 2024 10:20", 2024, 1, 15, 10, 20, 0, DateAccuracy)]
    [DataRow("15 Jan 2024", 2024, 1, 15, 0, 0, 0, DateAccuracy)]
    public void EvalDT_Rfc822Date_ReturnsItsTimeAndAccuracy(string text, int year, int month, int day, int hour, int minute, int second, int accuracy)
    {
        (PythonStructTime time, ParseDateTimeContext context) = Evaluate(text, null);

        Assert.AreEqual(new PythonStructTime(year, month, day, hour, minute, second, 0, 1, -1), time);
        Assert.AreEqual(accuracy, context.Accuracy);
    }

    /// <summary>Lines 1053-1058: a W3C-DTF date gives all six accuracies, even with no time, and the tail <c>(0, 0, 0)</c>.</summary>
    [TestMethod]
    [DataRow("2024-01-15T10:20:30Z", 2024, 1, 15, 10, 20, 30)]
    [DataRow("2024-01-15", 2024, 1, 15, 0, 0, 0)]
    public void EvalDT_W3dtfDate_ReturnsItsTimeAndEveryAccuracy(string text, int year, int month, int day, int hour, int minute, int second)
    {
        (PythonStructTime time, ParseDateTimeContext context) = Evaluate(text, null);

        Assert.AreEqual(new PythonStructTime(year, month, day, hour, minute, second, 0, 0, 0), time);
        Assert.AreEqual(DateAccuracy | TimeAccuracy, context.Accuracy);
    }

    /// <summary>Lines 1060-1061: text that is neither falls back to <c>time.localtime()</c> and adds no accuracy.</summary>
    [TestMethod]
    public void EvalDT_NoMatch_ReturnsLocalTime()
    {
        (PythonStructTime time, ParseDateTimeContext context) = Evaluate("next tuesday", null);

        Assert.AreEqual(new PythonStructTime(2024, 7, 1, 12, 0, 0, 0, 183, 1), time);
        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>Lines 1038 and 1053: a given <c>sourceTime</c> skips both parsers and comes back as it is.</summary>
    [TestMethod]
    public void EvalDT_ExplicitSourceTime_ReturnsIt()
    {
        PythonStructTime source = new(2020, 2, 29, 1, 2, 3, 5, 60, 0);

        (PythonStructTime time, ParseDateTimeContext context) = Evaluate("Mon, 15 Jan 2024 10:20:30 GMT", source);

        Assert.AreEqual(source, time);
        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>Line 1036 then line 230: blank text strips to <c>''</c>, whose split has no <c>data[0]</c>.</summary>
    [TestMethod]
    public void EvalDT_BlankText_RaisesIndexError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Evaluate(" \t ", null));

        Assert.AreEqual("IndexError", error.TypeName);
    }

    /// <summary>Line 1035: <c>self.currentContext</c> outside <c>context()</c> raises <c>RuntimeError</c>.</summary>
    [TestMethod]
    public void EvalDT_NoContext_RaisesRuntimeError()
    {
        ParseDateTimeCalendar calendar = new();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => calendar.EvalDT("2024", null));

        Assert.AreEqual("RuntimeError", error.TypeName);
    }

    private static (PythonStructTime Time, ParseDateTimeContext Context) Evaluate(string text, PythonStructTime? sourceTime)
    {
        PythonStructTimeTests.FixedTimeProvider clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));
        ParseDateTimeCalendar calendar = new(new ParseDateTimeConstants(clock), ParseDateTimeCalendar.VersionContextStyle);
        return calendar.RunInContext(context => (calendar.EvalDT(text, sourceTime), context));
    }
}
