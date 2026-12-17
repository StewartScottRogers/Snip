using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>Pins parsedatetime 2.6's <c>Calendar.__init__</c>, <c>context</c> and <c>currentContext</c> (<c>__init__.py</c> lines 247-295).</summary>
[TestClass]
public sealed class ParseDateTimeCalendarTests
{
    /// <summary>Line 254: <c>constants=None</c> builds <c>Constants()</c>; <c>version</c> defaults to <c>VERSION_FLAG_STYLE</c> (1).</summary>
    [TestMethod]
    public void Constructor_Defaults_BuildConstantsAndFlagStyle()
    {
        ParseDateTimeCalendar calendar = new();

        Assert.AreEqual("en_US", calendar.Ptc.LocaleId);
        Assert.AreEqual(ParseDateTimeCalendar.VersionFlagStyle, calendar.Version);
        Assert.AreEqual(1, ParseDateTimeCalendar.VersionFlagStyle);
        Assert.AreEqual(2, ParseDateTimeCalendar.VersionContextStyle);
    }

    /// <summary>agate's <c>Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE)</c> keeps both.</summary>
    [TestMethod]
    public void Constructor_GivenConstantsAndContextStyle_KeepsThem()
    {
        ParseDateTimeConstants constants = new();

        ParseDateTimeCalendar calendar = new(constants, ParseDateTimeCalendar.VersionContextStyle);

        Assert.AreSame(constants, calendar.Ptc);
        Assert.AreEqual(2, calendar.Version);
    }

    /// <summary>Lines 283-291 <c>context</c>: an inner context's accuracy is added to the outer one when it closes.</summary>
    [TestMethod]
    public void RunInContext_Nested_UpdatesOuterContext()
    {
        ParseDateTimeCalendar calendar = new();

        ParseDateTimeContext outer = calendar.RunInContext(outerContext =>
        {
            outerContext.UpdateAccuracy(ParseDateTimeContext.AccuracyYear);
            int innerAccuracy = calendar.RunInContext(innerContext =>
            {
                Assert.AreSame(innerContext, calendar.CurrentContext);
                innerContext.UpdateAccuracy(ParseDateTimeContext.AccuracyHour);
                return innerContext.Accuracy;
            });
            Assert.AreEqual(ParseDateTimeContext.AccuracyHour, innerAccuracy);
            return outerContext;
        });

        Assert.AreEqual(ParseDateTimeContext.AccuracyYear | ParseDateTimeContext.AccuracyHour, outer.Accuracy);
    }

    /// <summary>Lines 293-295 <c>currentContext</c>: with no context open, <c>RuntimeError('context stack is empty')</c>.</summary>
    [TestMethod]
    public void CurrentContext_NoneOpen_RaisesRuntimeError()
    {
        ParseDateTimeCalendar calendar = new();
        calendar.RunInContext(static context => context.Accuracy);

        PythonException exception = Assert.ThrowsExactly<PythonException>(() => calendar.CurrentContext);

        Assert.AreEqual("RuntimeError", exception.TypeName);
        Assert.AreEqual("context stack is empty", exception.Message);
    }

    /// <summary>As in the <c>@contextlib.contextmanager</c> generator, an exception in the block leaves the context on the stack.</summary>
    [TestMethod]
    public void RunInContext_BodyThrows_LeavesContextOpen()
    {
        ParseDateTimeCalendar calendar = new();

        Assert.ThrowsExactly<InvalidOperationException>(() => calendar.RunInContext<int>(static _ => throw new InvalidOperationException()));

        Assert.AreEqual(0, calendar.CurrentContext.Accuracy);
    }
}
