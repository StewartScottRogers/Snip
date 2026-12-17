using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

/// <summary>Pins parsedatetime 2.6's <c>context.py</c> <c>pdtContext</c>.</summary>
[TestClass]
public sealed class ParseDateTimeContextTests
{
    /// <summary>context.py lines 66-78: <c>ACU_*</c> are powers of two; <c>ACU_DATE</c> and <c>ACU_TIME</c> their unions.</summary>
    [TestMethod]
    public void AccuracyFlags_ArePowersOfTwoAndUnions()
    {
        Assert.AreEqual(15, ParseDateTimeContext.AccuracyDate);
        Assert.AreEqual(496, ParseDateTimeContext.AccuracyTime);
        Assert.AreEqual(256, ParseDateTimeContext.AccuracyNow);
    }

    /// <summary>context.py lines 147-172: <c>hasDate</c>, <c>hasTime</c>, <c>dateTimeFlag</c> and <c>hasDateOrTime</c>.</summary>
    [TestMethod]
    [DataRow(0, false, false, 0, false)]
    [DataRow(ParseDateTimeContext.AccuracyDay, true, false, 1, true)]
    [DataRow(ParseDateTimeContext.AccuracyHour, false, true, 2, true)]
    [DataRow(ParseDateTimeContext.AccuracyYear | ParseDateTimeContext.AccuracyNow, true, true, 3, true)]
    public void Flags_FollowAccuracy(int accuracy, bool hasDate, bool hasTime, int dateTimeFlag, bool hasDateOrTime)
    {
        ParseDateTimeContext context = new(accuracy);

        Assert.AreEqual(hasDate, context.HasDate);
        Assert.AreEqual(hasTime, context.HasTime);
        Assert.AreEqual(dateTimeFlag, context.DateTimeFlag);
        Assert.AreEqual(hasDateOrTime, context.HasDateOrTime);
    }

    /// <summary>context.py line 131 <c>updateAccuracy</c>: integers are ored in; names go through <c>_ACCURACY_REVERSE_MAPPING</c>; line 140 <c>update</c>.</summary>
    [TestMethod]
    public void UpdateAccuracy_IntegersAndNames_AreOredIn()
    {
        ParseDateTimeContext context = new();

        context.UpdateAccuracy(ParseDateTimeContext.AccuracyYear, ParseDateTimeContext.AccuracyMonth);
        context.UpdateAccuracy("days", "tonight");
        ParseDateTimeContext other = new(ParseDateTimeContext.AccuracySecond);
        other.Update(context);

        Assert.AreEqual(1 | 2 | 8 | 16, context.Accuracy);
        Assert.AreEqual(1 | 2 | 8 | 16 | 128, other.Accuracy);
    }

    /// <summary><c>_ACCURACY_REVERSE_MAPPING[acc]</c> raises <c>KeyError</c> for a name it lacks.</summary>
    [TestMethod]
    public void UpdateAccuracy_UnknownName_RaisesKeyError()
    {
        PythonException exception = Assert.ThrowsExactly<PythonException>(() => new ParseDateTimeContext().UpdateAccuracy("fortnight"));

        Assert.AreEqual("KeyError", exception.TypeName);
        Assert.AreEqual("'fortnight'", exception.Message);
    }

    /// <summary>context.py line 174 <c>__repr__</c> and <c>__eq__</c>.</summary>
    [TestMethod]
    public void ToStringAndEquals_FollowReprAndEq()
    {
        Assert.AreEqual("pdtContext()", new ParseDateTimeContext().ToString());
        Assert.AreEqual(
            "pdtContext(accuracy=pdtContext.ACU_YEAR | pdtContext.ACU_MIN | pdtContext.ACU_NOW)",
            new ParseDateTimeContext(1 | 64 | 256).ToString());
        Assert.AreEqual(new ParseDateTimeContext(3), new ParseDateTimeContext(3));
        Assert.AreEqual(new ParseDateTimeContext(3).GetHashCode(), new ParseDateTimeContext(3).GetHashCode());
        Assert.AreNotEqual(new ParseDateTimeContext(3), new ParseDateTimeContext(4));
        Assert.IsFalse(new ParseDateTimeContext(3).Equals("pdtContext"));
    }
}
